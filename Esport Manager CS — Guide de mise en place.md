# Esport Manager CS — Guide de mise en place

Nov 27, 2026 · @Milooze

## En bref

Oui, passe sur Claude Code. C'est lui qui travaillera dans le dossier du jeu sur ton PC : il pilote Unity, lance les tests, commit, et garde la mémoire du projet d'une session à l'autre. Ce chat claude.ai tourne sur un environnement distant : bien pour réfléchir au game design, pas pour développer un jeu Unity en continu. Garde le Projet « Esport Manager » de claude.ai pour les discussions ; la source de vérité sera le dépôt git.

| Outil | Verdict | Rôle dans le projet |
| --- | --- | --- |
| Claude Code (app desktop, onglet Code, ou terminal) | Indispensable | Développe, recherche, documente, coordonne les sous-agents |
| Unity 6 + plugin officiel Unity pour Claude Code | Recommandé | Moteur ; 29 skills dont UI Toolkit, pilotage de l'éditeur par la Unity CLI |
| Git + GitHub (dépôt privé) | Indispensable | Historique, sauvegarde, retour arrière |
| Higgsfield | Utile, à partir de la phase art | Direction artistique, maquettes UI, logos d'équipes fictives, visages des jeunes joueurs générés, musique, sons, trailer |
| Claude in Chrome | Ponctuel | Lire une page que WebFetch ne sait pas lire, avec ton accord ; jamais d'extraction en masse |
| Meshy | Optionnel, plus tard | 3D seulement si tu valides une vue 3D (gaming house, match en 3D) |
| Unreal Engine | Déconseillé ici | Un manager, c'est surtout de l'interface et des données. Unreal est lourd pour ça, ses Blueprints sont des fichiers binaires peu éditables par une IA, et son serveur MCP officiel est encore expérimental |

## Avant de commencer : trois réalités

**1. Le créneau n'est pas vide.** [Esports Manager 2026](https://store.steampowered.com/app/2749950/Esports_Manager_2026/) (Neurona Games, édité par indie.io) est sorti sur Steam en juillet 2026 : CS2, plus de 325 équipes et 1 900 joueurs réels, vue de match top-down, consignes eco/full buy et timeouts ([Automaton](https://automaton-media.com/articles/newsjp/20260707-453726/)). Les tests lui reprochent un manque de finition, trop d'informations à l'écran et des noms modifiés pour certaines équipes faute de licence ([rdy.gg](https://rdy.gg/en/cs2/news/esports-manager-2026-review)). [ShotCaller 26](https://store.steampowered.com/app/1878980) vise le même public. Ta différence : un monde historique qui démarre en 1999 et évolue vraiment. Claude étudiera ces jeux en phase 1.

**2. Les vrais noms posent problème dès que le jeu sort de ton PC.** Je ne suis pas juriste, mais les faits sont nets :

- « Counter-Strike » est une marque de Valve. Valve a prévenu le remake fan CS:Legacy que l'usage de l'IP pourrait exiger une licence séparée ([bo3.gg](https://bo3.gg/news/cslegacy-may-not-be-released-valve-opposes-the-use-of-counter-strike-ip)).
- Football Manager licencie les noms de joueurs via FIFPRO ([footballmanager.com](https://www.footballmanager.com/news/football-manager-and-fifpro-extend-long-running-partnership)). L'esport n'a pas d'équivalent : il faut négocier organisation par organisation.
- Parade d'architecture : un jeu de base neutre (pas de marque Valve, cartes originales, équipes fictives) qui charge une base de données externe, avec un éditeur. Pour toi, un pack « réel » s'importe en local, comme les packs de noms et de logos de Football Manager. Le gameplay ne change pas et une sortie Steam reste possible.
- Dramas : pour les vrais joueurs, uniquement des faits documentés. Les dramas générés restent de la fiction neutre (conflit de rôle, contrat, mal du pays) ; jamais de triche, de crime ou d'addiction inventés à une personne réelle.

**3. Les données ne se récupèrent pas n'importe comment.**

- Liquipedia est la meilleure source historique. Son texte est sous CC-BY-SA 3.0 : attribution obligatoire, et une base dérivée reste sous la même licence ([Liquipedia](https://liquipedia.net/starcraft/Help:Reusing_and_remixing_Liquipedia_content)). Le scraping des pages HTML est interdit ; l'API MediaWiki est limitée à 1 requête toutes les 2 s (1 toutes les 30 s pour `action=parse`) et prévue pour l'édition. Pour ton usage, demande un accès à l'API LiquipediaDB ([conditions](https://liquipedia.net/api-terms-of-use)).
- HLTV n'a pas d'API publique et se protège derrière Cloudflare : pas d'extraction automatique, lecture ponctuelle seulement.
- Les attributs des joueurs (visée, game sense, leadership…) n'existent nulle part. Claude les estimera à partir des palmarès, rôles et distinctions, avec une méthode écrite, comme les scouts de Football Manager. C'est le plus gros chantier du réalisme.

## Choix techniques

**Unity 6 en C#, avec un noyau de simulation indépendant du moteur.** Unity a un plugin officiel pour Claude Code, son UI Toolkit s'écrit en fichiers texte (UXML/USS) que Claude édite proprement, et une vue radar 2D comme une 3D ultérieure y sont simples. Le noyau en C# pur se teste et tourne sans interface : Claude peut simuler 1999 → aujourd'hui en arrière-plan pour caler le réalisme.

&#91;embedded content: architecture · noyau, modules de jeu, données, interface\]

La base historique vit en fichiers texte versionnés : chaque fait a sa source et git montre chaque correction. Chaque jeu est un module derrière la même interface, donc la phase 2 ajoute VALORANT ou LoL sans réécrire le cœur.

Alternative : une app web (TypeScript + Tauri) est encore plus simple à piloter pour une IA, mais tu perds le plugin Unity et la 3D facile. Mon conseil reste Unity.

## Étape 1 — Installer la base (Windows)

1. **Abonnement Claude.** Claude Code demande un plan Pro, Max, Team, Enterprise ou un compte Console ; le plan gratuit n'y donne pas accès. Pour des sessions longues en autonomie, Max évite de buter sur les limites d'usage.
2. **Claude Code.** Soit l'app desktop Claude (onglet Code), soit le terminal. Dans PowerShell : `irm https://claude.ai/install.ps1 | iex`, puis `claude --version` et `claude doctor`. Reste en Windows natif, pas en WSL : Unity tourne sous Windows et l'intégration Chrome ne fonctionne pas dans WSL.
3. **Git for Windows**, avec Git LFS coché à l'installation. Claude Code s'en sert pour son outil Bash ; LFS sort les images et les sons de l'historique texte.
4. **Node.js LTS** (CLI Higgsfield, serveur Meshy) et **Python 3** (scripts d'ingestion et de validation des données).
5. **Unity CLI** (Windows 10 21H1 minimum) : `winget install Unity.CLI`, puis `unity --version` et `unity auth login` avec ton compte Unity. Le skill `new-unity-project` du plugin Unity installera l'éditeur Unity 6 pendant la création du projet.
6. **GitHub.** Crée un dépôt privé vide `esport-manager` et garde son URL pour la phase 3.
7. **Dossier du projet** : `C:\Dev\EsportManager`, chemin court, sans espace ni accent.

## Étape 2 — Connecter les outils

Tu peux coller ces commandes à Claude Code en phase 0 : il les lance lui-même, tu ne gères que les connexions de compte et les clés.

**Plugin Unity**, dans une session `claude` :

```
/plugin marketplace add Unity-Technologies/unity-agent-plugin
/plugin install unity@unity-agent-plugin
```

Vérifie avec `/unity:`. Les skills qui pilotent l'éditeur demandent la Unity CLI, le package Pipeline dans le projet (`unity pipeline install`) et l'éditeur ouvert ; `unity status` confirme le lien. Le plugin passe par la CLI ; le serveur MCP Unity est un complément optionnel (`unity mcp configure`). [Doc Unity](https://docs.unity.com/en-us/ai/unity-plugin/claude-code)

**Higgsfield** : pour Claude Code, Higgsfield recommande sa CLI plutôt que le MCP ([aide Higgsfield](https://higgsfield.ai/creator-hub/help-center/integrations/how-do-i-connect-higgsfield-to-ai-agent)) :

```
npm i -g @higgsfield/cli
higgsfield auth login
npx skills add higgsfield-ai/skills
```

Abonnement payant requis. Chaque génération lancée par un agent consomme des crédits, même avec un plan « illimité », qui ne vaut que sur higgsfield.ai. Ton prompt de référence traitait les crédits comme illimités ; le prompt maître les plafonne.

**Meshy (plus tard)** : crée une clé API sur meshy.ai, puis dis à Claude Code : « Installe le serveur MCP Meshy pour moi. Docs : https://github.com/meshy-dev/meshy-mcp-server. Clé : MESHY\_API\_KEY=msy\_… ». C'est la méthode proposée par [Meshy](https://www.meshy.ai/mcp), et elle évite les pièges de syntaxe de PowerShell.

**Claude in Chrome** : installe l'extension Claude depuis le Chrome Web Store, connectée au même compte que Claude Code, puis lance `claude --chrome` ou `/chrome` quand tu en as besoin. L'activer par défaut charge ses outils dans chaque session et consomme du contexte ([doc](https://code.claude.com/docs/en/chrome)).

**Liquipedia** : demande un accès à l'API LiquipediaDB. Range la clé dans une variable d'environnement Windows `LPDB_API_KEY`, jamais dans le dépôt.

## Étape 3 — Régler l'autonomie

Le mode **auto** est celui qu'il te faut : un modèle séparé examine chaque action avant exécution, bloque ce qui dépasse ta demande et les actions risquées (code téléchargé exécuté, force push, `git reset --hard`, envoi de données sensibles). Il est disponible sur tous les plans ([doc](https://code.claude.com/docs/en/permission-modes)).

- Active-le dans ton fichier utilisateur `C:\Users\<toi>\.claude\settings.json` ; placé dans le settings.json du projet, ce réglage est ignoré. Dans l'app desktop : sélecteur de mode sous la zone de saisie, puis Auto.

```json
{ "permissions": { "defaultMode": "auto" } }
```

- Dans le projet, `.claude/settings.json` reçoit des garde-fous qui font respecter les conditions des sites de données. Claude passera par l'API Liquipedia dans ses scripts, jamais par les pages :

```json
{
  "permissions": {
    "deny": [
      "WebFetch(domain:liquipedia.net)",
      "WebFetch(domain:hltv.org)",
      "WebFetch(domain:www.hltv.org)"
    ]
  }
}
```

- N'utilise pas `bypassPermissions` (`--dangerously-skip-permissions`) sur ton PC : la doc le réserve aux conteneurs ou VM isolés.
- Le mode auto se met en pause après 3 blocages d'affilée ou 20 au total : si Claude attend, c'est souvent ça.
- Pour les longues phases, `/goal` relance Claude tour après tour jusqu'à une condition vérifiable, jugée par un modèle séparé ([doc](https://code.claude.com/docs/en/goal)). Ajoute toujours une limite :

```
/goal La phase 5 du PROMPT_MAITRE.md est terminée : ses critères sont vérifiés, les tests passent, le rapport de calibration est écrit et STATUS.md est à jour, ou arrête-toi après 60 tours
```

- Claude ne travaille que si ton PC reste allumé et la session ouverte : désactive la mise en veille pendant les longues phases, et relis les commits, car le mode auto réduit les demandes sans garantir l'absence d'erreur.

## Étape 4 — Mémoire et documentation

Claude repart d'un contexte vide à chaque session : la persistance vient de fichiers dans le dépôt. Le prompt maître les fait créer en phase 3.

| Fichier | Rôle | Écrit par |
| --- | --- | --- |
| `CLAUDE.md` | Règles du projet, chargées à chaque session ; moins de 200 lignes, sinon Claude les suit moins bien | Claude, toi pour corriger |
| `.claude/rules/*.md` | Règles ciblées par dossier (données, simulation, UI), chargées quand Claude touche ces fichiers | Claude |
| `Docs/STATUS.md` | Où on en est et prochaine action ; lu en début de session, mis à jour en fin | Claude |
| `Docs/JOURNAL.md`, `DECISIONS.md`, `CHANGELOG.md` | Historique honnête, décisions argumentées, versions | Claude |
| `Research/` et `Data/` | Recherches sourcées et base historique, un fichier par joueur, équipe ou tournoi | Sous-agent historien |
| Auto memory | Notes que Claude prend seul sur tes corrections et préférences | Claude |
| `.claude/agents/` | Sous-agents : historien, ingénieur données, designer simulation, designer UI, critique QA | Claude |
| `.claude/skills/` | Procédures répétables : ajouter une entité sourcée, simuler une période, revue de réalisme | Claude |

Le critique QA compte le plus : il relit le travail sans l'avoir produit, ce qui évite que Claude valide ses propres erreurs. Un hook pourra aussi réinjecter `STATUS.md` après une compaction du contexte ; Claude le configurera ([doc mémoire](https://code.claude.com/docs/en/memory)).

## Étape 5 — Lancer le projet

1. Copie `PROMPT_MAITRE.md` (joint dans le chat et rangé dans ton Projet claude.ai) dans `C:\Dev\EsportManager`.
2. Ouvre Claude Code dans ce dossier, en mode Auto. App desktop : choisis le dossier. Terminal : `cd C:\Dev\EsportManager` puis `claude`.
3. Premier message : « Lis PROMPT\_MAITRE.md en entier et exécute-le à partir de la phase 0. Pose tes questions groupées aux portes prévues. »
4. Les phases 0 et 1 tournent seules (outils, puis recherche). Claude s'arrête à la phase 2 pour tes décisions.
5. Après la phase 3, ferme et relance Claude Code depuis le dossier pour qu'il charge le nouveau `CLAUDE.md`.
6. Pour les phases longues (4, 5 et 7), lance un `/goal` avec la condition de fin de la phase.
7. Pour suivre : `Docs/STATUS.md`, `Docs/JOURNAL.md`, l'historique git et les rapports de calibration. Pour reprendre la dernière session : `claude --continue`.

## Les décisions qui te reviennent

À chaque porte, répondre « choisis » laisse Claude trancher et documenter son choix dans `DECISIONS.md`.

| Moment | Décision | Pourquoi c'est à toi |
| --- | --- | --- |
| Avant de lancer | Projet perso ou sortie publique | Fixe le modèle de données (pack réel séparé) et le risque légal |
| Avant de lancer | Plafond de crédits Higgsfield et Meshy par phase | Argent réel |
| Phase 2 | Piliers, périmètre de la première version, vue de match, modèle d'évolution du monde | Définit le jeu |
| Phase 6 | Direction artistique de l'interface | Identité visuelle |
| À tout moment | Chrome, création de compte, dépense, suppression de travail, question légale | Demande obligatoire inscrite dans `CLAUDE.md` |

## Coûts à prévoir

| Poste | Coût | Remarque |
| --- | --- | --- |
| Claude | Plan Pro minimum, Max conseillé | Le volume d'usage est le vrai goulot d'un projet autonome |
| Higgsfield | Abonnement payant + crédits à chaque génération | Seulement à partir de la phase art |
| Meshy | Crédits API | Seulement si une vue 3D est validée |
| API LiquipediaDB | Selon le plan accordé | Tarifs non publiés dans les conditions d'utilisation |
| Unity | Unity Personal gratuit | Suffisant pour un projet perso |

## Sources

- Claude Code : [installation](https://code.claude.com/docs/en/setup), [modes de permission](https://code.claude.com/docs/en/permission-modes), [/goal](https://code.claude.com/docs/en/goal), [mémoire et CLAUDE.md](https://code.claude.com/docs/en/memory), [Chrome](https://code.claude.com/docs/en/chrome), [règles de permission](https://code.claude.com/docs/en/permissions)
- Unity : [plugin pour Claude Code](https://docs.unity.com/en-us/ai/unity-plugin/claude-code), [annonce et liste des skills](https://unity.com/blog/unity-plugin-for-claude-code), [Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli)
- Unreal : [Unreal MCP (Epic)](https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-mcp-in-unreal-editor), [support MCP expérimental de l'UE 5.8](https://cryptobriefing.com/unreal-engine-5-8-mcp-server-support/)
- Higgsfield : [connexion à un agent](https://higgsfield.ai/creator-hub/help-center/integrations/how-do-i-connect-higgsfield-to-ai-agent)
- Meshy : [intégration IA](https://docs.meshy.ai/en/api/ai), [page MCP](https://www.meshy.ai/mcp)
- Données : [conditions de l'API Liquipedia](https://liquipedia.net/api-terms-of-use), [réutilisation du contenu Liquipedia](https://liquipedia.net/starcraft/Help:Reusing_and_remixing_Liquipedia_content), [bibliothèque HLTV non officielle et Cloudflare](https://awesome.ecosyste.ms/projects/github.com%2Fgigobyte%2Fhltv)
- Concurrence : [Esports Manager 2026 sur Steam](https://store.steampowered.com/app/2749950/Esports_Manager_2026/), [Automaton](https://automaton-media.com/articles/newsjp/20260707-453726/), [test rdy.gg](https://rdy.gg/en/cs2/news/esports-manager-2026-review), [ShotCaller 26](https://store.steampowered.com/app/1878980)
- Légal : [CS:Legacy et l'IP Counter-Strike](https://bo3.gg/news/cslegacy-may-not-be-released-valve-opposes-the-use-of-counter-strike-ip), [Football Manager et FIFPRO](https://www.footballmanager.com/news/football-manager-and-fifpro-extend-long-running-partnership)
