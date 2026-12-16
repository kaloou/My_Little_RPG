const API = 'http://localhost:5100/api';
const RAYON = 2; // vision 5x5

const carte = document.getElementById('carte');
const tuiles = new Map(); // "x,y" -> tuile connue
let jeton = localStorage.getItem('jeton');
const cases = new Map(); // "x,y" -> { etat, div } déjà affichée, réutilisée d'un déplacement à l'autre
let perso = null;
let selection = null; // clé "x,y" de la tuile sélectionnée
let enDeplacement = false;

async function api(chemin, options = {}) {
	const reponse = await fetch(API + chemin, {
		...options,
		headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${jeton}` },
	});
	if (reponse.status === 401 && chemin !== '/auth/login') deconnecter();
	if (!reponse.ok) throw new Error(await reponse.text());
	return reponse.status === 204 ? null : reponse.json();
}

function memoriser(liste) {
	for (const t of liste) tuiles.set(`${t.positionX},${t.positionY}`, t);
}

function remplirListe(id, champs) {
	document.getElementById(id).replaceChildren(...Object.entries(champs).flatMap(([nom, valeur]) => {
		const dt = document.createElement('dt');
		const dd = document.createElement('dd');
		dt.textContent = nom;
		dd.textContent = valeur;
		return [dt, dd];
	}));
}

function afficherInfos() {
	remplirListe('infos', {
		Nom: perso.nom, Niveau: perso.niveau, Expérience: `${perso.experience} / ${perso.experienceRequise}`,
		PV: `${perso.pointsVie} / ${perso.pointsVieMax}`, Force: perso.force,
		Défense: perso.defense, Position: `(${perso.positionX}, ${perso.positionY})`,
		Domicile: perso.domicileX === null ? 'Ville la plus proche' : `(${perso.domicileX}, ${perso.domicileY})`,
	});
}

function afficherSelection() {
	const t = tuiles.get(selection);
	document.getElementById('aide-selection').hidden = Boolean(t);
	if (!t) return remplirListe('selection', {});
	const m = t.monstre;
	remplirListe('selection', {
		Position: `(${t.positionX}, ${t.positionY})`, Type: t.type,
		Traversable: t.traversable ? 'Oui' : 'Non', Visites: t.nbVisites,
		Monstre: m ? m.nom : 'Aucun',
		...(m && {
			'Type du monstre': [m.type1, m.type2].filter(Boolean).join(', '),
			Niveau: m.niveau, PV: `${m.pointsVieActuels} / ${m.pointsVieMax}`,
			Force: m.force, Défense: m.defense, 'XP donnée': m.experienceDonnee,
		}),
	});
}

// Recharge la tuile : un autre joueur a pu blesser ou vaincre son monstre depuis.
async function chargerTuile(x, y) {
	try {
		memoriser([await api(`/Tuile/${x}/${y}`)]);
		selection = `${x},${y}`;
		afficherSelection();
		dessinerCarte();
		erreur('');
	} catch (e) { erreur(e.message); }
}

function creerCase(x, y) {
	const div = document.createElement('div');
	div.className = 'tuile';
	if (x < 0 || y < 0 || x > 49 || y > 49) {
		div.classList.add('hors');
		return div;
	}

	const t = tuiles.get(`${x},${y}`);
	if (!t) {
		div.classList.add('vide');
		const bouton = document.createElement('button');
		bouton.textContent = '?';
		bouton.title = 'Explorer';
		bouton.onclick = () => chargerTuile(x, y);
		div.appendChild(bouton);
		return div;
	}

	const img = document.createElement('img');
	img.src = `assets/tiles/${t.imageUrl}`;
	img.alt = t.type;
	div.appendChild(img);
	if (t.monstre) {
		const sprite = document.createElement('img');
		sprite.className = 'monstre';
		sprite.src = t.monstre.spriteUrl;
		sprite.alt = t.monstre.nom;
		const niveau = document.createElement('span');
		niveau.className = 'niveau';
		niveau.textContent = `Niv. ${t.monstre.niveau}`;
		div.append(sprite, niveau);
	}
	div.role = 'button';
	div.tabIndex = 0;
	div.onclick = () => chargerTuile(x, y);
	div.onkeydown = (e) => { if (e.key === 'Enter') chargerTuile(x, y); };
	return div;
}

// Ne recrée une case que si son apparence a changé : les autres restent affichées telles quelles.
function obtenirCase(x, y) {
	const cle = `${x},${y}`;
	const t = tuiles.get(cle);
	const etat = t && `${t.imageUrl}|${t.monstre?.monstreId}|${t.monstre?.niveau}`;
	if (!cases.has(cle) || cases.get(cle).etat !== etat) cases.set(cle, { etat, div: creerCase(x, y) });
	const { div } = cases.get(cle);
	div.classList.toggle('joueur', x === perso.positionX && y === perso.positionY);
	div.classList.toggle('selectionnee', cle === selection);
	return div;
}

function dessinerCarte() {
	const visibles = [];
	for (let y = perso.positionY - RAYON; y <= perso.positionY + RAYON; y++)
		for (let x = perso.positionX - RAYON; x <= perso.positionX + RAYON; x++)
			visibles.push(obtenirCase(x, y));

	for (const div of [...carte.children]) if (!visibles.includes(div)) div.remove();
	visibles.forEach((div, i) => { if (carte.children[i] !== div) carte.insertBefore(div, carte.children[i] ?? null); });
}

function erreur(message) {
	document.getElementById('erreur-jeu').textContent = message;
}

function majEtat({ personnage, tuiles: voisines }) {
	perso = personnage;
	memoriser(voisines);
	afficherInfos();
	afficherSelection();
	dessinerCarte();
	erreur('');
}

function afficherCombat(combat, nomMonstre) {
	const zone = document.getElementById('combat');
	zone.className = combat?.issue.toLowerCase() ?? '';
	if (!combat) { zone.textContent = ''; return; }
	const issue = {
		VICTOIRE: `Victoire contre ${nomMonstre} ! +${combat.experienceGagnee} XP.`,
		INDECIS: `${nomMonstre} résiste, vous restez sur votre tuile.`,
		DEFAITE: `${nomMonstre} vous a vaincu. Retour à votre ville domicile, PV restaurés.`,
	}[combat.issue];
	const niveau = combat.niveauxGagnes ? ` Vous passez au niveau ${perso.niveau} !` : '';
	zone.textContent = `${issue}${niveau} Dégâts infligés : ${combat.degatsAuMonstre}, reçus : ${combat.degatsAuJoueur}.`;
}

async function deplacer(dx, dy) {
	if (enDeplacement) return; // une touche maintenue ne doit pas lancer plusieurs combats à la fois
	enDeplacement = true;
	const x = perso.positionX + dx;
	const y = perso.positionY + dy;
	const monstre = tuiles.get(`${x},${y}`)?.monstre;
	try {
		const etat = await api('/personnage/deplacer', { method: 'PUT', body: JSON.stringify({ x, y }) });
		// Après une défaite, la tuile du monstre n'est plus dans la réponse : on garde ses PV à jour.
		if (etat.combat?.issue === 'DEFAITE' && monstre) monstre.pointsVieActuels -= etat.combat.degatsAuMonstre;
		majEtat(etat);
		afficherCombat(etat.combat, monstre?.nom ?? 'Le monstre');
	} catch (e) {
		afficherCombat(null);
		erreur(e.message);
	} finally { enDeplacement = false; }
}

async function demarrerJeu() {
	try {
		majEtat(await api('/personnage/moi'));
		document.getElementById('auth').hidden = true;
		document.getElementById('jeu').hidden = false;
		document.getElementById('deconnexion').hidden = false;
	} catch { /* jeton invalide : on reste sur l'écran de connexion */ }
}

function deconnecter() {
	jeton = null;
	localStorage.removeItem('jeton');
	tuiles.clear();
	cases.clear();
	selection = null;
	afficherCombat(null);
	document.getElementById('auth').hidden = false;
	document.getElementById('jeu').hidden = true;
	document.getElementById('deconnexion').hidden = true;
}

for (const [id, route] of [['form-connexion', 'login'], ['form-inscription', 'register']]) {
	document.getElementById(id).addEventListener('submit', async (e) => {
		e.preventDefault();
		try {
			const reponse = await api(`/auth/${route}`, {
				method: 'POST',
				body: JSON.stringify(Object.fromEntries(new FormData(e.target))),
			});
			jeton = reponse.jeton;
			localStorage.setItem('jeton', jeton);
			document.getElementById('erreur-auth').textContent = '';
			await demarrerJeu();
		} catch (err) {
			document.getElementById('erreur-auth').textContent = err.message;
		}
	});
}

document.getElementById('deconnexion').onclick = async () => {
	await api('/auth/logout', { method: 'POST' }).catch(() => {});
	deconnecter();
};

document.querySelectorAll('#fleches button').forEach((b) =>
	b.addEventListener('click', () => deplacer(+b.dataset.dx, +b.dataset.dy)));

const touches = { ArrowUp: [0, -1], ArrowDown: [0, 1], ArrowLeft: [-1, 0], ArrowRight: [1, 0] };
document.addEventListener('keydown', (e) => {
	if (!perso || !touches[e.key] || document.getElementById('jeu').hidden || simulateur.open) return;
	e.preventDefault();
	const [dx, dy] = touches[e.key];
	// Touche maintenue : on peut marcher, mais chaque attaque demande un nouvel appui.
	if (e.repeat && tuiles.get(`${perso.positionX + dx},${perso.positionY + dy}`)?.monstre) return;
	deplacer(dx, dy);
});

// --- Simulateur de combat : hors ligne, mêmes formules que Api/Services/Combat.cs ---

const simulateur = document.getElementById('simulateur');
const simMonstre = document.getElementById('sim-monstre');
const simChamps = ['force', 'defense', 'pv'].map((c) => document.getElementById(`sim-${c}`));

const degats = (force, defense, facteur) => Math.max(0, Math.round((force - defense) * facteur));

// Parcourt uniformément les facteurs 0,8 à 1,25 des deux combattants et compte chaque issue.
function simuler(joueur, monstre) {
	const N = 200;
	const facteurs = Array.from({ length: N }, (_, i) => 0.8 + ((i + 0.5) / N) * 0.45);
	const issues = { victoire: 0, indecis: 0, defaite: 0 };
	for (const fj of facteurs) {
		const gagne = degats(joueur.force, monstre.defense, fj) >= monstre.pv;
		for (const fm of facteurs) {
			if (gagne) issues.victoire++;
			else if (degats(monstre.force, joueur.defense, fm) >= joueur.pointsVie) issues.defaite++;
			else issues.indecis++;
		}
	}
	for (const i in issues) issues[i] /= N * N;
	return {
		issues,
		auMonstre: [0.8, 1.25].map((f) => degats(joueur.force, monstre.defense, f)),
		auJoueur: [0.8, 1.25].map((f) => degats(monstre.force, joueur.defense, f)),
	};
}

function afficherSimulation() {
	if (!simChamps.every((c) => c.checkValidity()))
		return remplirListe('sim-resultat', { Résultat: 'Entrez des statistiques valides.' });

	const [force, defense, pv] = simChamps.map((c) => c.valueAsNumber);
	const { issues, auMonstre, auJoueur } = simuler(perso, { force, defense, pv });
	const chance = (p) => (p === 0 ? 'Impossible' : p < 0.01 ? 'Moins de 1 %' : p > 0.99 && p < 1 ? 'Plus de 99 %' : `${Math.round(p * 100)} %`);
	const plage = ([min, max]) => (min === max ? `${min}` : `${min} à ${max}`);
	const coups = (pvCible, [min, max]) => (max === 0 ? 'Jamais'
		: min === 0 ? `Au moins ${Math.ceil(pvCible / max)}`
			: plage([Math.ceil(pvCible / max), Math.ceil(pvCible / min)]));
	remplirListe('sim-resultat', {
		Victoire: chance(issues.victoire), 'Combat indécis': chance(issues.indecis), Défaite: chance(issues.defaite),
		'Dégâts infligés': plage(auMonstre), 'Dégâts reçus': plage(auJoueur),
		'Attaques pour le vaincre': coups(pv, auMonstre), 'Attaques avant votre défaite': coups(perso.pointsVie, auJoueur),
	});
}

function chargerMonstre() {
	const m = tuiles.get(simMonstre.value)?.monstre;
	if (m) [m.force, m.defense, m.pointsVieActuels].forEach((v, i) => { simChamps[i].value = v; });
	afficherSimulation();
}

document.getElementById('ouvrir-simulateur').onclick = () => {
	remplirListe('sim-joueur', { 'Votre force': perso.force, 'Votre défense': perso.defense, 'Vos PV': perso.pointsVie });
	const visibles = [...tuiles].filter(([, t]) => t.monstre
		&& Math.abs(t.positionX - perso.positionX) <= RAYON && Math.abs(t.positionY - perso.positionY) <= RAYON);
	simMonstre.replaceChildren(new Option('Saisie manuelle', ''), ...visibles.map(([cle, t]) =>
		new Option(`${t.monstre.nom}, niv. ${t.monstre.niveau} (${cle})`, cle, false, cle === selection)));
	chargerMonstre();
	simulateur.showModal();
};
simMonstre.onchange = chargerMonstre;
simChamps.forEach((c) => c.addEventListener('input', () => {
	simMonstre.value = '';
	afficherSimulation();
}));

// --- Mode clair / sombre ---

const boutonTheme = document.getElementById('theme');
function appliquerTheme(theme) {
	document.documentElement.dataset.theme = theme;
	localStorage.setItem('theme', theme);
	boutonTheme.textContent = theme === 'sombre' ? 'Mode clair' : 'Mode sombre';
}
boutonTheme.onclick = () => appliquerTheme(document.documentElement.dataset.theme === 'sombre' ? 'clair' : 'sombre');
appliquerTheme(document.documentElement.dataset.theme);

if (jeton) demarrerJeu();
