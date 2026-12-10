using System;
using Emignatik.NxFileViewer.Utils.MVVM.Localization;
using LibHac.Ncm;

namespace Emignatik.NxFileViewer.Localization.Keys;

public class LocalizationKeys_FR : LocalizationKeysBase, ILocalizationKeys
{
    public string Batch_CopyArchiveMember => "Copie depuis l’archive : {0} · {1} / {2}";
    public string KeysValidation_ConsolePresent => "Clés de console présentes (format vérifié) : {0}";
    public string KeysValidation_ConsoleMissing => "Clés de console manquantes : {0}";
    public string KeysValidation_ConsoleInvalid => "Clés de console au format non valide : {0}";
    public string Nand_DriveNotElevated => "NxFileViewer s’exécute sans droits d’administrateur. Si Windows refuse l’accès à un disque physique, relancez le programme avec « Exécuter en tant qu’administrateur ».";
    public string BatchPackages_ExpandAll => "Développer tous les paquets multiples";
    public string Features_Nup => "Prise en charge de NUP (expérimentale)";
    public string Features_NupDisabled => "La prise en charge de NUP est désactivée. Activez-la dans les paramètres.";

    public string Info_Credits => "Contributions et remerciements";
    public string Info_Licenses => "Textes des licences";

    public string PluginLog_Title => "Niveaux de journalisation des plugins";
    public string PluginLog_Inherit => "Utiliser le réglage général";
    public string PluginLog_Off => "Désactivé";
    public string PluginLog_Tip => "Le niveau du plugin remplace le minimum général pour ses messages dans la vue et le fichier journal.";

    public string Update_X64Only => "x64 uniquement";
    public string Update_X64WindowsRequired => "nécessite Windows 64 bits";
    public string Update_SwitchToX64 => "Passer en 64 bits";
    public string Update_SwitchToX64Confirm => $"Passer à {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} {{0}} (64 bits, avec .NET) ? L’application se fermera et redémarrera.";
    public string Update_SwitchToX64ConfirmStandard => $"Passer à {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} {{0}} (64 bits) ? Le runtime .NET 10 Desktop (x64) doit être installé. L’application se fermera et redémarrera.";
    public string Update_SwitchToX64ConfirmAvaloniaRuntime => $"Passer à {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} {{0}} (64 bits) ? Le runtime .NET 10 (x64) doit être installé. L’application se fermera et redémarrera.";
    public string Update_SwitchToX64Unavailable => "Aucun paquet 64 bits compatible avec la variante installée n’est disponible.";
    public string Update_RollbackConfirm => $"Restaurer la version précédente du programme ? {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} sera fermé et redémarré. Supprimer les anciennes versions supprime aussi cette possibilité de restauration.";
    public string Storage_Downloads => "Vider le cache des téléchargements";
    public string Storage_Sessions => "Supprimer les anciennes sessions GUI";
    public string Storage_DownloadConfirm => "Supprimer définitivement ces téléchargements NSZ en cache ?\n\n{0}\n\nLes plugins installés sont conservés. Ces fichiers pourront être téléchargés de nouveau.";
    public string Storage_SessionConfirm => "Supprimer définitivement ces sessions GUI Kronos ?\n\n{0}\n\nATTENTION : tous leurs fichiers, résultats et paramètres seront supprimés. Sauvegardez les fichiers nécessaires. Les installations Kronos sont conservées.";
    public string Storage_DownloadEmpty => "Aucun téléchargement supprimable. Les fichiers ouverts ou protégés sont conservés.";
    public string Storage_SessionEmpty => "Aucune session Kronos supprimable. Seules les sessions de plus de 24 heures sont proposées. Fermez les consoles Kronos, Python et cmd. Les sessions avec des clés ou des fichiers verrouillés sont conservées.";
    public string Storage_Done => "{0} élément(s) supprimé(s).";
    public string Update_Cleanup => "Supprimer les anciennes versions";
    public string Update_CleanupConfirm => "Supprimer définitivement ces anciennes versions ou sauvegardes de mise à jour ?\n\n{0}\n\nCes versions de repli ne seront plus disponibles. La version actuelle et les exécutables personnalisés configurés sont conservés.";
    public string Update_CleanupEmpty => "Aucune ancienne version à supprimer. Les mises à jour en cours, récentes ou échouées sont conservées.";
    public string Update_CleanupDone => "{0} ancienne(s) version(s) ou sauvegarde(s) supprimée(s).";
    public string BatchDetails_Show => "Afficher le volet de détails";
    public string BatchDetails_Hide => "Masquer le volet de détails";
    public string BatchPackages_SummaryOrder => "Utiliser l’ordre original des paquets dans les résumés";
    public string BatchPackages_SummaryOrderTip => "Désactivé (par défaut) : les valeurs de chaque colonne regroupée sont triées indépendamment de l’ordre des paquets.\n\n- Type : Base / Update / DLC.\n- Version, version affichée et version minimale du système : la plus élevée d’abord, par exemple 22.0.0 / 17.0.0 / 2.0.0. Les composantes sont comparées numériquement.\n- Clé maître : révision la plus élevée d’abord, par exemple MasterKey 10 / MasterKey 9 / MasterKey 2.\n- Autres textes et identifiants : ordre alphabétique croissant (A–Z), sans distinction de casse.\n\nChaque colonne est triée séparément. Des valeurs à la même position dans différentes colonnes ne correspondent donc pas forcément au même paquet.\n\nActivé : les valeurs conservent l’ordre original des paquets dans le fichier.\n\nS’applique aussi aux exports CSV/Excel regroupés. L’ordre et la numérotation des lignes individuelles (::1, ::2, …) restent inchangés.";
    public string BatchPackages_Title => "Paquets multiples";
    public string BatchPackages_Display => "Afficher les paquets sur des lignes distinctes (::1, ::2, …)";
    public string BatchPackages_Export => "Exporter les paquets sur des lignes distinctes (::1, ::2, …)";
    public string BatchPackages_Tip => "Chaque ligne affiche les métadonnées d’un paquet. Le chemin, la taille, la vérification et les actions concernent le fichier conteneur entier. Affichage et export sont indépendants.";
    public string BatchExport_Title => "Export par lot";
    public string BatchExport_VisibleOnly => "Exporter uniquement les colonnes visibles dans l’ordre du tableau (sinon : toutes dans l’ordre par défaut)";
    public string BatchExport_Format => "Format d’export par défaut";
    public string BatchExport_NoColumns => "Aucune colonne visible. Affichez au moins une colonne avant l’export.";
    public string BatchExport_InvalidExtension => "Choisissez un nom de fichier .csv ou .xlsx.";
    public string Package_PublicationRecovery => "La publication a été interrompue. Les fichiers validés sont conservés dans les dossiers suivants. Un dossier contenant NXFV-INCOMPLETE.txt est incomplet.";
    public string Features_PackageOperations => "Activer fusion / séparation / NSP ↔ XCI (expérimental)";
    public string Features_PackageOperationsDisabled => "Cette fonction expérimentale est désactivée. Activez-la dans Paramètres → Fonctions et redémarrez l’application.";
    public string Package_Title => "Fusionner / Séparer / Convertir (expérimental)";
    public string Package_Engine => "Moteur de paquets";
    public string RustBackend_Title => "nscb_rust – moteur";
    public string RustBackend_Tip => "NxFileViewer utilise ce moteur pour la compression et les opérations internes sur les paquets. NSCB Desktop ajoute une interface facultative.";
    public string RustDesktop_Title => "NSCB Desktop – interface externe facultative";
    public string RustDesktop_Tip => "Ajoute une fenêtre indépendante à nscb_rust. Le moteur nscb_rust est nécessaire ; cette interface ne l'est pas pour les fonctions internes de NxFileViewer.";
    public string Package_RustPath => "cxfcxf / nscb_rust — exécutable";
    public string Package_KronosPath => "Kronos — dossier portable (runtime et ztools)";
    public string Package_Tip => "Appliquez les paramètres avant de démarrer. Sélectionnez une version par titre. Les sources sont conservées et les résultats sont enregistrés dans un nouveau dossier. Les boutons de téléchargement installent et activent directement le moteur. nscb_rust peut être sélectionné séparément pour la compression.";
    public string Package_MergeNsp => "Fusionner → NSP";
    public string Package_MergeXci => "Fusionner → XCI";
    public string Package_ConvertNsp => "Convertir → NSP";
    public string Package_ConvertXci => "Convertir → XCI";
    public string Batch_SplitAllPackages => "Séparer tous les multipaquets…";
    public string Batch_MergeAllPackages => "Fusionner les paquets…";
    public string Batch_KeepSourceFormat => "Conserver le format source (NSP/XCI)";
    public string Batch_MergeByGame => "Par ID de jeu (jeu + mises à jour + DLC)";
    public string Batch_MergeAcrossGames => "Paquet de plusieurs jeux";
    public string Batch_StartPackageJob => "Démarrer";
    public string Batch_PackageSkipped => "Non traités :";
    public string Batch_MergeAutoSplitPrompt => "Des paquets de plusieurs jeux avec des contenus supplémentaires correspondants ont été trouvés. Les séparer temporairement puis les fusionner par ID de jeu ? Les fichiers originaux sont conservés.";
    public string Batch_MergeNeedsSplit => "Plusieurs jeux : séparer au préalable";
    public string Batch_MergeUnknownGame => "ID de jeu incertain : analyser à nouveau";
    public string Batch_MergeSingleFile => "Aucun autre paquet pour ce jeu";
    public string Package_SplitNotRequired => "Ce fichier ne contient pas plusieurs contenus à séparer. Séparation ignorée.";
    public string Package_Split => "Séparer le contenu → NSP";
    public string Package_SplitXci => "Séparer le contenu → XCI";
    public string Package_Destination => "Choisir le dossier de sortie";
    public string Package_Inputs => "Choisir des fichiers NSP/XCI locaux";
    public string Package_Done => "Dossier de sortie : ";
    public string Package_Missing => "Le moteur sélectionné est absent ou incomplet.";
    public string Package_Invalid => "La validation a échoué. Aucun résultat n’a été publié.";
    public string Package_Ready => "Prêt";
    public string Package_Apply => "Paramètre enregistré : ";

    public string XciRepair_Title => "Réparer le conteneur XCI";
    public string XciRepair_Inspect => "Recherche d’erreurs de structure XCI connues…";
    public string XciRepair_Prompt => "Une erreur de conteneur connue et réparable a été détectée dans « {0} » : {1}\n\nCréer et ouvrir une copie réparée ? L’original restera inchangé. La copie sera entièrement vérifiée avant sa publication.";
    public string XciRepair_HeaderIssue => "L’en-tête Gamecard ne correspond pas au contenu.";
    public string XciRepair_LayoutIssue => "Les tailles des entrées après décompression sont incorrectes. Le XCZ correspondant dans le même dossier permet la correction.";
    public string XciRepair_SaveCopy => "Enregistrer la copie XCI réparée";
    public string XciRepair_Copying => "Copie du XCI pour réparation…";
    public string XciRepair_Verifying => "Vérification du XCI réparé";
    public string XciRepair_NewFileRequired => "Choisissez un nouveau nom se terminant par .xci. Aucun fichier existant ne sera écrasé.";
    public string XciRepair_SourceChanged => "Le fichier ou sa source XCZ a changé depuis la vérification. Ouvrez-le à nouveau.";
    public string XciRepair_VerificationFailed => "La copie réparée a échoué au contrôle d’intégrité.";
    public string XciRepair_Failed => "La réparation n’a pas abouti. L’original reste inchangé.\n\n{0}";
    public string Features_Nand => "Activer les fonctions NAND";
    public string Features_NandDisabled => "Les fonctions NAND sont désactivées. Activez-les dans les paramètres et redémarrez.";
    public string Features_DirectStarts => "Lancement direct des interfaces externes";
    public string Features_NszGui => "Lancement direct de NSZ";
    public string Features_NandGui => "Lancement direct de NxNandManager";
    public string Features_RustDesktopGui => "Lancer l'interface externe facultative NSCB Desktop";
    public string Features_KronosGui => "Lancement direct de Kronos / NSC_BUILDER";
    public string Plugin_General => "Général";
    public string Plugin_Compression => "Compresser / Décompresser";
    public string Plugin_Install => "Installer le plugin";
    public string Output_Title => "Dossier de sortie";
    public string Output_NextToSource => "À côté de la source";
    public string Output_ActionSubdirectory => "Sous-dossier par action";
    public string Output_Custom => "Dossier personnalisé";
    public string Output_Browse => "Parcourir …";
    public string Output_Merge => "Fusion";
    public string Output_Split => "Division";
    public string Output_Compression => "Compression";
    public string Output_Decompression => "Décompression";
    public string Output_OpenBatch => "Ouvrir dans Batch";
    public string Output_Defaults => "Dossiers de sortie par défaut";
    public string Output_Engine => "Moteur";
    public string Batch_GameSorting => "Afficher les multipaquets séparément (:1, :2 …)";
    public string Batch_GameSortAlphabetical => "Trier par titre du jeu de base";
    public string Features_NszPlugin => "Activer la compression / décompression";
    public string Features_NandPlugin => "Activer le plugin NxNandManager";
    public string Features_Firmware => "Activer la vérification du firmware";
    public string Features_FirmwareDisabled => "La vérification du firmware est désactivée. Activez-la dans les paramètres et redémarrez.";
    public string Features_Title => "Fonctions optionnelles";
    public string Features_Plugins => "Activer les plugins (NSZ / NxNandManager)";
    public string Features_Mtp => "Activer MTP (expérimental)";
    public string Features_Restart => "Les modifications prennent effet après le redémarrage de l’application.";
    public string Features_PluginsDisabled => "Les plugins sont désactivés. Activez-les dans les paramètres et redémarrez.";

    public string Nand_Detected => "Signatures NAND détectées. Intégrité non vérifiée.";
    public string Nand_OpenSave => "Ouvrir la sauvegarde";
    public string Nand_LeaveSave => "Retour à la partition";
    public string Nand_ExportSave => "Exporter la sauvegarde…";
    public string Nand_ExplorerTitle => "Titre";
    public string Nand_ExplorerUserId => "ID utilisateur";
    public string Nand_NameCandidate => "Candidat NAND identifié par le nom du fichier. Consultez les informations NAND pour confirmer et obtenir les détails.";
    public string Nand_Installed => "Plugin NxNandManager installé";
    public string Nand_CustomUpdate => "Effacez puis appliquez le chemin EXE personnalisé pour utiliser les téléchargements gérés.";
    public string Nand_Updating => "Téléchargement et vérification de NxNandManager…";
    public string Nand_Open => "Ouvrir un dump NAND…";
    public string Nand_Info => "Informations NAND";
    public string Nand_Export => "Exporter la partition…";
    public string Nand_SettingsTip => "Le chemin installé est renseigné automatiquement. Gérez les versions dans Mises à jour. Un exécutable personnalisé différent reste intact.";
    public string Nand_BisKeys => $"Fichier de clés BIS (facultatif ; vide = prod.keys actif de {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)})";
    public string Nand_Tip => "Ouvrez un dump NAND (premier fichier pour un dump fractionné). L’export copie la partition telle quelle, sans déchiffrement. Configurez NxNandManager dans Paramètres → Plugins.";
    public string Nand_NewTarget => "Choisissez un nouveau fichier local. Les fichiers existants ne peuvent pas être remplacés.";
    public string Nand_SourceMissing => "Le fichier source NAND est absent ou n’est pas local.";
    public string Nand_NotInstalled => "NxNandManager non installé. Installez-le dans Paramètres → Updates → Plugins.";
    public string Nand_OpenDrive => "Ouvrir un lecteur…";
    public string Nand_Explorer => "Explorateur NAND";
    public string Nand_ExplorerUp => "Dossier parent";
    public string Nand_ExportFile => "Exporter le fichier…";
    public string Nand_ExplorerFolder => "Dossier";
    public string Nand_DriveTip => "Sélectionnez un lecteur NAND. Accès en lecture seule. Les disques physiques peuvent nécessiter des droits administrateur.";
    public string Nand_KeysMissing => "Le fichier de clés BIS configuré est introuvable.";
    public string Nand_ExportFailed => "NxNandManager n’a pas produit de fichier de partition non vide.";
    public string Nand_ExportDone => "Partition exportée.";
    public string Nand_Cancelled => "Annulé ou délai de la requête d’informations dépassé.";
    public string DataUpdate_Firmware => "Références firmware";
    public string DataUpdate_Title => "Mises à jour";
    public string DataUpdate_Titles => "Actualiser TitleDB";
    public string BatchNaming_Unchecked => "Non vérifié";
    public string DataUpdate_LocalFirmwareVersion => "Références locales jusqu'au firmware {0}.";
    public string DataUpdate_NoLocalFirmware => "Aucune référence locale de firmware installée.";
    public string DataUpdate_TitleCatalogDate => "TitleDB {0} : cache local actualisé le {1}.";
    public string DataUpdate_TitleCatalogMissing => "TitleDB {0} : aucun catalogue local.";
    public string DataUpdate_OnlineFirmwareVersion => "Références en ligne jusqu'au firmware {0}.";
    public string Keys_ExistingValidation => "Fichier existant :";
    public string Keys_IncomingValidation => "Nouveau fichier :";
    public string Keys_ReplaceDownloaded => "Utiliser les clés téléchargées et remplacer le fichier existant ?";
    public string Keys_SaveTicketKeys => "Enregistrer les clés de ticket manquantes dans title.keys";
    public string Keys_ImportTitleKeys => "Importer les clés de titre manquantes";
    public string Keys_ImportTitleKeysNoTarget => "Aucun fichier title.keys actif trouvé. Sélectionnez un fichier de destination et enregistrez les paramètres.";
    public string Keys_ImportTitleKeysResult => "Ajoutées : {0} · Lignes invalides ignorées : {1}";
    public string Keys_TicketConflict => "Conflit de clé de ticket pour {0} dans {1} : entrée existante conservée.";
    public string Keys_TicketSaved => "Clé de ticket pour {0} enregistrée dans {1}.";
    public string Tinfoil_StabilityHint => "Tinfoil peut être temporairement indisponible ou instable. En cas d echec, réessayez plus tard ou choisissez une autre source.";
    public string DataUpdate_TitleTip => "Actualise GitHub TitleDB pour la région enregistrée et US dans le dossier du programme. Le fournisseur sélectionné reste inchangé.";
    public string DataUpdate_FirmwareTip => "Les vérifications téléchargent les références sans cache permanent. Seul le bouton séparé enregistre le paquet hors ligne et sauvegarde les anciennes références.";
    public string DataUpdate_CheckFirmware => "Vérifier les références en ligne";
    public string DataUpdate_SaveFirmware => "Actualiser les références hors ligne";
    public string DataUpdate_Working => "Actualisation…";
    public string DataUpdate_TitlesDone => "TitleDB {0} actualisée : {1} entrées avec US.";
    public string DataUpdate_FirmwareSaved => "Références hors ligne actualisées : {0} fichiers.";
    public string DataUpdate_FirmwareChecked => "Références en ligne vérifiées : {0} fichiers, rien enregistré.";
    public string Update_Title => "Mises à jour du programme";
    public string Update_IncludePrereleases => "Inclure les préversions dans les mises à jour du programme";
    public string Update_Prerelease => "Préversion";
    public string Update_Auto => "Rechercher les mises à jour au démarrage";
    public string Update_Check => "Rechercher les mises à jour";
    public string Update_Install => "Télécharger et installer";
    public string Update_RateLimited => "Limite de requêtes GitHub atteinte. Réessayez après {0:g}.";
    public string Update_CachedAt => "Résultat enregistré le {0:g}.";
    public string Update_Checking => "Recherche de mises à jour…";
    public string Update_Current => "Aucune version publiée plus récente.";
    public string Component_UpdateAvailable => "Mise à jour disponible.";
    public string Component_NotInstalled => "Non installé.";
    public string Component_CustomVersion => "Version personnalisée : vérification automatique indisponible.";
    public string Update_Available => "La version {0} est disponible.";
    public string Update_Failed => "Échec de la mise à jour.";
    public string Update_Confirm => $"Télécharger et installer la version {{0}} ? {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} redémarrera. Les clés, paramètres et plugins sont conservés.";
    public string Update_Downloading => "Téléchargement et vérification…";
    public string Update_Installing => "Installation…";
    public string Update_Cancelled => "Mise à jour annulée.";
    public string Nsz_Engine => "Moteur de compression / décompression";
    public string Nsz_Mode => "Mode de compression";
    public string Nsz_ModeAuto => "Automatique (NSZ : solid, XCZ : blocs)";
    public string Nsz_ModeSolid => "Solid / sans blocs";
    public string Nsz_ModeBlock => "Compression par blocs";
    public string Nsz_BlockSize => "Taille des blocs";
    public string Nsz_ModeTip => "Solid compresse un peu mieux. Les blocs permettent des lectures rapides en arrière et aléatoires. Ces options concernent uniquement la compression.";
    public string Workspace_Plugins => "Plugins";
    public string Workspace_Home => "Accueil";
    public string Workspace_File => "Vérification de fichier";
    public string Workspace_Menu => "Menu principal";
    public string Nsz_Replace => "Remplacer";
    public string Nsz_Number => "Enregistrer avec un numéro";
    public string TitlePage_Custom => "Personnalisée";
    public string Info_WithRuntime => "Avec .NET intégré";
    public string Info_WithoutRuntime => "Sans .NET intégré — nécessite .NET 10 Desktop Runtime";
    public string Info_Description => $"{(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} affiche et vérifie les fichiers Nintendo Switch : NSP, NSZ, XCI, XCZ, NCA, ZIP et 7z, le firmware et la conversion NSZ.";
    public string Info_Shortcuts => "Raccourcis clavier";
    public string Info_Interface => "Interface";
    public string Info_ProgramDelivery => "Paquet de l’application";
    public string Info_Report => "Signaler un bug ou demander une fonctionnalité";
    public string Info_ReportIssue => "Signaler un problème";
    public string Info_Polls => "Sondages";
    public string Info_ViewPolls => "Voir les sondages";
    public string Info_OnePoll => "Un sondage ouvert";
    public string Info_OpenPolls => "{0} sondages ouverts";
    public string Info_SupportId => "Identifiant d’assistance";
    public string Info_RefreshSupportId => "Actualiser l’identifiant d’assistance";
    public string Info_CopySupportId => "Copier";
    public string Info_SearchReports => "Rechercher mes signalements";
    public string Info_SupportPublic => "Visible publiquement dans vos signalements.";
    public string Info_SupportUnavailable => "Aucun service de signalement valide n’est configuré pour l’identifiant d’assistance.";
    public string Info_SupportChecking => "Vérification de l’identifiant d’assistance…";
    public string Info_SupportFailed => "Impossible de vérifier l’identifiant d’assistance. L’identifiant affiché provient de la dernière requête réussie.";
    public string Info_License => "Licence du programme";
    public string Info_ThirdParty => "Mentions relatives aux composants tiers";
    public string Info_Coffee => "Offrez-moi un café";
    public string Info_SupportMe => "Soutenez-moi";
    public string SystemReport_Disable => "Désactiver";
    public string SystemReport_Enable => "Activer";
    public string SystemReport_ClosingHint => "Choisis Activer ou Désactiver. L’application attend ta réponse et mémorise ce choix. Tu peux le modifier dans les paramètres.";
    public string SystemReport_Explanation => "Le rapport système indique quels systèmes d’exploitation et versions (par exemple Windows 10 ou Windows 11), architectures, environnements .NET et versions de l’application sont utilisés.\n\nMerci de activer le rapport système si tu le souhaites. Tes données m’aident à orienter mes tests et le développement vers les systèmes que vous utilisez au quotidien. Merci pour ton soutien !\n\nL’application ne mesure pas le temps d’utilisation. Les graphiques publics présentent des chiffres agrégés.\n\nLe rapport contient un identifiant dérivé localement de l’identifiant d’installation de Windows, les versions de l’application et de sa compilation, le système d’exploitation et la plateforme, les architectures du processus et du système, WPF/Avalonia, le mode de distribution de .NET, sa version et son identifiant d’exécution.\n\nLe service conserve le dernier rapport et des relevés journaliers pour suivre l’évolution. L’identifiant stable peut être associé en interne à tes demandes d’assistance. Les données sont donc pseudonymisées. L’identifiant Windows d’origine, ton nom d’affichage, les noms de fichiers, les chemins personnels, le contenu des fichiers et les journaux de session ne sont pas transmis.\n\nL’envoi se fait par HTTPS au démarrage, tous les 7 jours si les rapports système sont activés. Si le service est indisponible, l’application démarre normalement. Tu peux modifier cette option dans Paramètres → Programme.";
    public string SystemReport_Heading => "Envoyer le rapport système ?";
    public string SystemReport_Title => "Rapport système";
    public string Feedback_AccountName => "Compte GitHub : {0}";
    public string Polls_Refresh => "Actualiser";
    public string Polls_ServiceUnavailable => "Le service de sondages n’est pas configuré.";
    public string Polls_Loading => "Chargement des sondages…";
    public string Polls_None => "Aucun sondage pour le moment.";
    public string Polls_DeclineHint => "Ne pas participer masque le rappel. Vous pourrez changer d’avis plus tard.";
    public string Polls_LoadFailed => "Impossible de charger les sondages. Actualisez la liste avant de réessayer pour vérifier si votre réponse a été enregistrée.";
    public string Polls_Declined => "Vous ne participez pas.";
    public string Polls_Saved => "Votre réponse a été enregistrée.";
    public string Polls_Closed => "Terminé";
    public string Polls_Open => "Ouvert";
    public string Polls_FreeTextHint => "Le texte libre est visible uniquement par le responsable (2 000 caractères maximum).";
    public string Polls_Responses => "réponses";
    public string Polls_SendResponse => "Envoyer la réponse";
    public string Polls_ResponseRequired => "Saisissez une réponse.";
    public string Polls_Removed => " (Supprimé)";
    public string Polls_Votes => "votes";
    public string Polls_YourVote => " · Votre vote";
    public string Polls_Vote => "Voter";
    public string Polls_ChoiceRequired => "Choisissez une réponse.";
    public string Polls_Rejoin => "Participer finalement";
    public string Polls_Decline => "Ne pas participer";
    public string Feedback_Title => "Signaler un bug ou demander une fonctionnalité";
    public string Feedback_Notice => "Utilisez ce formulaire pour signaler un bug ou demander une fonctionnalité. Le signalement sera public sur GitHub. Retirez les informations personnelles du texte.";
    public string Feedback_SignInNotice => "GitHub : connectez-vous d’abord. Aucun signalement ne sera envoyé à cette étape.";
    public string Feedback_DisplayName => "Nom d’affichage sans GitHub (facultatif)";
    public string Feedback_DisplayNameHint => "Visible publiquement dans le ticket. Les lettres, chiffres, espaces, points, _ et - sont autorisés.";
    public string Feedback_Subject => "Titre";
    public string Feedback_Description => "Description (bug ou demande de fonctionnalité)";
    public string Feedback_SignIn => "Se connecter avec GitHub";
    public string Feedback_SendSignedIn => "Signaler sur GitHub (avec connexion)";
    public string Feedback_AccountDescription => "Signaler avec votre compte GitHub";
    public string Feedback_SendAnonymous => "Signaler sur GitHub (sans connexion)";
    public string Feedback_IncludeLog => "Partager un extrait anonymisé du journal dans le ticket GitHub public";
    public string Feedback_PrivateLog => "Envoyer le journal de session original en privé au responsable";
    public string Feedback_PrivateLogHint => "Fichier intact, 5 Mio maximum. Il peut contenir des noms et des chemins personnels. Le téléchargement est réservé aux administrateurs connectés. Les deux options sont indépendantes.";
    public string Feedback_LogPreview => "Extrait anonymisé du journal (à vérifier et modifiable avant l’envoi)";
    public string Feedback_InvalidServiceUrl => "L’adresse du service de signalement est invalide.";
    public string Feedback_ServiceRequired => "Configurez le service de signalement pour envoyer des rapports depuis l’application.";
    public string Feedback_IdLoadFailed => "Impossible de charger l’identifiant : ";
    public string Feedback_ConfirmInBrowser => "GitHub : confirmez la connexion dans votre navigateur…";
    public string Feedback_AccountNameUnavailable => "Compte GitHub connecté (nom indisponible)";
    public string Feedback_UpdateAccountService => "Connexion confirmée. Mettez à jour le service de signalement pour afficher le nom du compte.";
    public string Feedback_SignInSucceeded => "GitHub : connexion réussie. Vous pouvez maintenant envoyer le signalement.";
    public string Feedback_SignInUnsupported => "GitHub : le service de signalement ne prend pas encore en charge cette connexion.";
    public string Feedback_DeployService => "Déployez la version actuelle de tools/feedback/public/report.php sur le serveur. Aucun signalement n’a été envoyé.";
    public string Feedback_SignInRateLimited => "GitHub : trop de tentatives de connexion. Réessayez plus tard.";
    public string Feedback_NotSent => "Aucun signalement n’a été envoyé.";
    public string Feedback_SignInFailed => "GitHub : la connexion a échoué ou a expiré. Reconnectez-vous.";
    public string Feedback_CheckSignIn => "Aucun signalement n’a été envoyé. Vérifiez la connexion et confirmez l’authentification dans votre navigateur.";
    public string Feedback_ReadSessionLogFailed => "Impossible de lire le journal de la session actuelle.";
    public string Feedback_SignInFirst => "GitHub : connectez-vous d’abord.";
    public string Feedback_FieldsRequired => "Remplissez les deux champs.";
    public string Feedback_InvalidDisplayName => "Utilisez uniquement les caractères autorisés dans le nom d’affichage.";
    public string Feedback_SystemIdUnavailable => "Impossible de déterminer l’identifiant système.";
    public string Feedback_LogExcerpt => "Journal de session (extrait)";
    public string Feedback_ReportTooLong => "Le signalement est trop long. Raccourcissez la description ou l’extrait du journal.";
    public string Feedback_Preparing => "Préparation du signalement…";
    public string Feedback_OriginalLogTooLarge => "Le journal de session original dépasse la limite de 5 Mio.";
    public string Feedback_OriginalLogUnreadable => "Impossible de lire le journal de session original. Le signalement n’a pas été envoyé.";
    public string Feedback_ReportWithLogTooLarge => "Le signalement avec le journal original est trop volumineux.";
    public string Feedback_Sending => "Envoi du signalement…";
    public string Feedback_PrivateLogUnsupported => "Le service n’a pas confirmé la prise en charge du journal privé. Mettez à jour le service web.";
    public string Feedback_PrivateLogUnconfirmed => " Le stockage du journal privé n’a pas été confirmé. Mettez à jour le service web.";
    public string Feedback_SignInExpired => "GitHub : la connexion a expiré. Reconnectez-vous.";
    public string Feedback_NotAccepted => "Le signalement n’a pas été accepté.";
    public string Feedback_ReportRateLimited => "Trop de signalements. Réessayez plus tard.";
    public string Feedback_SavedConfirmationIncomplete => "Signalement enregistré pour le responsable (reçu {0}). La confirmation GitHub n’a pas abouti.";
    public string Feedback_ConfirmationPending => "GitHub : confirmation en attente.";
    public string Feedback_CreationUnconfirmed => "Impossible de confirmer la création du ticket. Vérifiez les tickets GitHub avant de réessayer.";
    public string Feedback_SavedDeliveryPending => "Signalement enregistré pour le responsable (reçu {0}). L’envoi à GitHub est en attente.";
    public string Feedback_AuthorizationIncomplete => " L’autorisation GitHub n’a pas abouti. Le responsable peut toujours lire le signalement.";
    public string Feedback_DeliveryReview => " Le responsable vérifiera l’envoi.";
    public string Feedback_IssueCreated => "Ticket créé.";
    public string DataMigrationTitle => "Transférer les données de l’application";
    public string DataLocation_Title => "Dossier de données";
    public string DataLocation_Choose => "Quel dossier de données existant souhaitez-vous utiliser ?";
    public string DataLocation_DeleteOthers => "Supprimer définitivement les dossiers de données non sélectionnés";
    public string DataLocation_DeleteDetails => "Les paramètres, les clés et tous les autres fichiers de ces dossiers seront supprimés :";
    public string DataLocation_DeleteFailed => "Certains dossiers non sélectionnés n’ont pas pu être entièrement supprimés.";
    public string DataLocation_Portable => "À côté du programme";
    public string DataLocation_Documents => "Documents";
    public string DataLocation_Local => "Données locales de l’utilisateur";
    public string DataLocation_Active => "actif";
    public string DataLocation_Destination => "Dossier de destination";
    public string DataLocation_ExistingAtStartup => "Vous pourrez sélectionner ce dossier existant au prochain démarrage.";
    public string DataLocation_Move => "Déplacer le dossier de données…";
    public string DataLocation_RestartMove => "Redémarrer NxFileViewer et déplacer les données vers ce dossier ?";
    public string DataLocation_RestartMerge => "Redémarrer NxFileViewer pour transférer les données ? Les fichiers transférés avec succès seront supprimés de leur emplacement d’origine. Les fichiers qui diffèrent seront conservés.";
    public string DataLocation_StartupOffer => "Transférer les anciennes données de l’application ? Les originaux des fichiers copiés et vérifiés seront supprimés. Les fichiers qui diffèrent seront conservés à leur emplacement d’origine.";
    public string DataLocation_Preparing => "Préparation du transfert…";
    public string DataLocation_Copying => "Copie des données de l’application…";
    public string DataLocation_Cleaning => "Vérification des copies et suppression des originaux…";
    public string DataLocation_Moving => "Déplacement du dossier de données…";
    public string DataLocation_Moved => "Dossier de données déplacé vers {0}.";
    public string DataLocation_Complete => "Transfert terminé. Fichiers copiés : {0}, originaux supprimés : {1}, fichiers différents conservés : {2}.";
    public string DataLocation_Error => "Impossible d’ouvrir le dossier de données.";
    public string DataLocation_Retry => "Réessayer";
    public string DataLocation_CancelMove => "Annuler le déplacement";
    public string PluginLayout_Title => "Mettre à jour les dossiers des modules";
    public string PluginLayout_Offer => "Déplacer les modules gérés dans des dossiers actifs fixes et archiver leurs anciennes versions au format ZIP ?";
    public string PluginLayout_Progress => "Mise à jour des dossiers des modules et création des sauvegardes ZIP…";
    public string DataMigrationConfirm => "Copier les données dans le nouveau dossier ? Les fichiers existants seront conservés.";
    public string DataMigrationComplete => "Fichiers copiés : {0}. Déjà présents : {1}. Redémarrez NxFileViewer.";
    public string LinuxShortcuts => "Raccourcis";
    public string LinuxShortcutMenu => "Créer dans le menu des applications";
    public string LinuxShortcutDesktop => "Créer sur le bureau";
    public string LinuxShortcutNoDesktop => "Aucun dossier de bureau n’est configuré.";
    public string LinuxShortcutCreated => "Raccourci créé";
    public string LinuxShortcutAllow => "Selon votre bureau, choisissez une fois « Autoriser le lancement ».";
    public string LinuxShortcutNoExecutable => "Impossible de trouver le chemin du programme.";
    public string BatchHistory_Show => "Afficher";
    public string BatchHistory_LoadedNotice => "Chargé depuis l’historique.\nLe logo n’a pas été enregistré.";
    public string BatchHistory_Title => "Dernières vérifications";
    public string BatchHistory_SaveLogos => "Enregistrer les logos dans l'historique";
    public string BatchHistory_Enable => "Enregistrer l’historique des vérifications";
    public string BatchHistory_Limit => "Nombre de vérifications conservées (1–100)";
    public string BatchHistory_Resume => "Reprendre";
    public string Dialog_Yes => "Oui";
    public string Dialog_No => "Non";
    public string Nsz_Cancel => "Annuler";
    public string Nsz_DeleteSourcePrompt => "Supprimer les sources après conversion et vérification réussies ? Elles sont conservées en cas d’échec.";
    public string Nsz_SourceDeleted => "Source supprimée";
    public string Nsz_SourceDeleteFailed => "Impossible de supprimer la source";
    public string Nsz_Compress => "Compresser et vérifier…";
    public string Nsz_Decompress => "Décompresser et vérifier…";
    public string Nsz_CompressValid => "Compresser les fichiers valides…";
    public string Nsz_DecompressValid => "Décompresser les fichiers valides…";
    public string Nsz_Update => "Installer / mettre à jour le plugin…";
    public string Nsz_Rollback => "Utiliser la version précédente";
    public string Nsz_SelectDestination => "Choisir le dossier de destination";
    public string Nsz_PythonRuntimeFailed => "NSZ ne peut pas charger sa DLL Python intégrée. Le démarrage échoue avant la vérification des clés ou fichiers. Choisissez une autre CLI NSZ fonctionnelle dans Paramètres → Plugin nicoboss/nsz.";
    public string Nsz_NotInstalled => "Plugin nicoboss/nsz non installé.";
    public string Nsz_Updating => "Mise à jour du plugin NSZ…";
    public string Nsz_SourceSize => "Taille originale (octets)";
    public string Nsz_OutputSize => "Taille finale (octets)";
    public string Nsz_Verified => "Résultat vérifié";
    public string Nsz_Summary => "{0} convertis et vérifiés ; {1} échecs ; {2} non traités. Les originaux sont conservés.";
    public string Nsz_SettingsTip => "Moteur et chemins de compression / décompression. Les chemins installés sont renseignés automatiquement. Source et résultat sont vérifiés ; gérez les versions dans Mises à jour.";
    public string Nsz_CheckUpdates => "Rechercher les mises à jour stables avant conversion";
    public string Nsz_Level => "Niveau de compression (1–22)";
    public string Nsz_OutputExists => "Le fichier cible existe déjà :";
    public string Nsz_SourceInvalid => "Échec de vérification de la source :";
    public string Nsz_OutputInvalid => "Échec de vérification du résultat :";
    public string Nsz_OutputMissing => "NSZ n’a pas créé le fichier attendu.";
    public string Nsz_KeysMissing => "Aucun fichier prod.keys chargé.";
    public string Nsz_Incompatible => "Cette CLI NSZ ne prend pas en charge les options requises.";
    public string Nsz_OfflineFallback => "Mise à jour indisponible ; utilisation de la version NSZ installée.";
    public string Firmware_NoReferences => "Empreintes indisponibles : GitHub inaccessible et références locales absentes ou invalides.";
    public string Firmware_LoadingOnline => "Chargement des empreintes depuis GitHub…";
    public string Firmware_OnlineSource => "Source : GitHub (chargée pour cette vérification).";
    public string Firmware_OfflineSource => "GitHub indisponible. Empreintes fournies utilisées ; des firmwares récents peuvent manquer.";
    public string Firmware_BrowseZip => "Choisir un ZIP / 7z…";
    public string Firmware_NcaMatches => "Cette NCA figure dans les versions suivantes :";
    public string Firmware_Versions => "Version(s) du firmware";
    public string Firmware_Title => "Vérification du firmware";
    public string Firmware_Unknown => "Aucune référence de firmware correspondante.";
    public string Firmware_Summary => "{0}/{1} fichiers valides ; manquants : {2}, modifiés : {3}, supplémentaires : {4}, doublons : {5}.";
    public string Firmware_Missing => "Manquant";
    public string Firmware_Changed => "Modifié (taille/SHA-256)";
    public string Firmware_Renamed => "Nom incorrect (contenu identique)";
    public string Firmware_RenamedSummary => "Noms incorrects : {0}.";
    public string Firmware_Extra => "NCA supplémentaire";
    public string Firmware_Duplicate => "Nom en double";

    public override bool IsFallback => true;
    public override string DisplayName => "Français";
    public override string CultureName => "fr-FR";
    public override string LanguageAuto => "Automatique";

    public string FileNotSupported_Log => "Fichier «{0}» non supporté.";
    public string OpenSdCard => "Ouvrir une carte SD";
    public string OpenSdContents => "Ouvrir le contenu de la carte SD";
    public string OpenSdContentsTip => "Sélectionnez la carte SD ou un dossier Contents. Utilisez le sélecteur au-dessus de la vue d’ensemble pour passer d’un contenu Nintendo à un contenu emuMMC détecté. Les contenus chiffrés nécessitent les clés SD correspondantes.";
    public string OpenFile_Filter => "Fichiers Nintendo Switch (*.nsp;*.nsz;*.xci;*.xcz;*.nca;*.nro;*.zip;*.7z;*.bin;*.img;*.00)|*.nsp;*.nsz;*.xci;*.xcz;*.nca;*.nro;*.zip;*.7z;*.bin;*.img;*.00|Paquets de jeux Switch (*.nsp;*.nsz;*.xci;*.xcz)|*.nsp;*.nsz;*.xci;*.xcz|Archives (*.zip;*.7z)|*.zip;*.7z|Fichiers de contenu Switch (*.nca)|*.nca|Images NAND et dumps fractionnés (*.bin;*.img;*.00)|*.bin;*.img;*.00|Tous les fichiers (*.*)|*.*";
    public string MenuItem_File => "Fichier";
    public string MenuItem_Open => "Ouvrir...";
    public string MenuItem_OpenLast => "Ouvrir le _dernier";
    public string MenuItem_Close => "Fermer";
    public string MenuItem_Exit => "Q_uitter";
    public string MenuItem_Tools => "Outils";
    public string MenuItem_CheckIntegrity => "Vérifier l'_intégrité";
    public string MenuItem_CheckDirectoryIntegrity => "Vérifier l’intégrité du dossier…";
    public string BatchNaming_Title => "Nommage";
    public string BatchNaming_Matches => "Conforme";
    public string BatchNaming_Differs => "Non conforme";
    public string BatchNaming_Check => "Vérifier les noms";
    public string BatchNaming_RenameAll => "Renommer les fichiers non conformes";
    public string BatchNaming_Error => "Erreur de nommage";
    public string BatchIntegrity_Title => "Vérification de fichiers par lot";
    public string BatchIntegrity_SelectDirectory => "Sélectionner le dossier des fichiers Switch";
    public string BatchIntegrity_Browse => "Parcourir…";
    public string BatchIntegrity_IncludeSubdirectories => "Inclure les sous-dossiers";
    public string BatchTable_Games => "Jeux";
    public string BatchTable_Type => "Type";
    public string BatchTable_ConfirmResetFiltersAndSort => "Réinitialiser la recherche, tous les filtres et le tri du tableau par lots ?";
    public string BatchTable_ConfirmResetColumns => "Rétablir la visibilité, l’ordre et la largeur par défaut de toutes les colonnes ? La disposition enregistrée sera remplacée.";
    public string BatchTable_OpenFileManager => "Ouvrir dans le gestionnaire de fichiers";
    public string BatchTable_ResetColumns => "Réinitialiser les colonnes";
    public string BatchTable_ConversionStatus => "État de conversion";
    public string BatchTable_OutputPath => "Chemin de sortie";
    public string BatchTable_Columns => "Colonnes…";
    public string BatchTable_Search => "Rechercher";
    public string BatchTable_All => "Tous";
    public string BatchTable_ResetFiltersAndSort => "Réinitialiser les filtres et le tri";
    public string BatchTable_ResetFilters => "Réinitialiser les filtres";
    public string BatchTable_ResetSort => "Réinitialiser le tri";
    public string BatchIntegrity_File => "Fichier";
    public string BatchIntegrity_Path => "Chemin";
    public string BatchIntegrity_Error => "Erreur";
    public string BatchIntegrity_NszDataCorrupted => "Le flux de données NSZ/NCZ compressé est endommagé ou incomplet (échec de la décompression Zstandard).";
    public string BatchIntegrity_IntegrityFailed => "La vérification d'intégrité n'a pas pu être terminée. Consultez le journal pour plus de détails.";
    public string PackageStructure_Filesystem => "Système de fichiers";
    public string Signature_Title => "Signature NCA";
    public string Signature_Passed => "Réussie";
    public string Signature_NotPassed => "Échouée";
    public string Signature_Unchecked => "Non vérifiée";
    public string ToolTip_PackageStructure => "Structure selon Nx Game Info :\nScene (XCI) : partitions Update, Normal et Secure.\nConverti (XCI) : uniquement Secure ; typique de NSP → XCI.\nScene (NSP) : legalinfo.xml, nacp.xml, programinfo.xml et cardspec.xml ; typique des releases BBB.\nHomebrew (NSP) : authoringtoolinfo.xml présent.\nCDN (NSP) : certificat (.cert) et ticket (.tik) ; typique des dumps eShop CDN.\nConverti (NSP) : contenus NCA/NCZ et autres fichiers, sans ticket/certificat ni marqueurs Scene/Homebrew. Cette classification structurelle ne prouve pas l’origine du paquet.\nSystème de fichiers : titres NAX0 installés sur une carte SD Switch.\nContenus NCA uniquement : le paquet ne contient que des fichiers .nca/.ncz, sans ticket, certificat ni fichiers XML supplémentaires. Cela peut arriver après un reconditionnement ou une conversion et ne prouve pas que des données du jeu manquent.\nIncomplet : aucun contenu NCA/NCZ, ticket sans certificat (ou inversement), ou partitions XCI hors des règles Scene/Converti. Cela décrit la structure du conteneur ; la vérification d’intégrité recherche les contenus manquants ou modifiés.\nNSZ/XCZ suivent les règles du paquet correspondant ; NCZ compte comme NCA.";
    public string ToolTip_NcaSignature => "Réussie : signatures NCA valides, attendues pour les titres officiels.\nÉchouée : au moins une signature NCA invalide ; possible pour les homebrews, anormal pour les titres officiels.\nNon vérifiée : vérification NCA non terminée. Lancez le contrôle d’intégrité.\nCette indication concerne les en-têtes NCA ; ACID est une signature NPDM distincte.";
    public string ToolTip_Permission => "Sûr : aucun accès aux services de fichiers ou bit 0x8000000000000000 absent.\nNon sûr : accès aux services de fichiers et bit 0x8000000000000000 présent (EraseMmc).\nDangereux : accès aux services de fichiers et masque 0xffffffffffffffff (toutes les permissions).\nNon sûr/Dangereux ne devrait concerner que les homebrews. Disponible uniquement pour les jeux de base et mises à jour. Ce classement ne constitue pas une évaluation complète de sécurité.";
    public string ToolTip_AcidSignature => "La signature ACID est un sceau numérique pour la section des autorisations de main.npdm. Elle décrit les services système et les fonctions du système de fichiers auxquels le programme peut accéder.\n\nSignification de l’état affiché :\n- Valid : la signature correspond aux données ACID vérifiées et à la clé de vérification utilisée.\n- Invalid : la vérification a échoué. Les données peuvent avoir été modifiées ou ne pas correspondre à la signature. Cela seul ne prouve pas la présence de logiciel malveillant.\n- Unchecked : la signature n’a pas été vérifiée. Sa validité reste indéterminée.\n- Champ vide : aucune information ACID disponible pour cet affichage.\n\nDifférence entre les contrôles :\n- Signature ACID : vérifie la section signée des autorisations du programme.\n- Signature NCA : vérifie l’en-tête NCA.\n- Integrity : vérifie le contenu des fichiers à partir de leurs empreintes.\n\nUne signature ACID valide ne garantit pas que tous les fichiers sont inchangés ni que le programme est inoffensif.";
    public string PackageStructure_Title => "Structure du paquet";
    public string PackageStructure_Scene => "Version Scene";
    public string PackageStructure_Cdn => "Copie CDN";
    public string PackageStructure_Converted => "Converti";
    public string PackageStructure_Homebrew => "Homebrew";
    public string PackageStructure_NcaOnly => "Contenus NCA uniquement";
    public string PackageStructure_Incomplete => "Incomplet";
    public string PackageStructure_Unknown => "Inconnu";
    public string FileInfo_FileSize => "Taille du fichier";
    public string FileInfo_CompressionRatio => "Taux de compression";
    public string FileInfo_Uncompressed => "décompressé";
    public string FileInfo_SystemUpdate => "Mise à jour système incluse (XCI)";
    public string BatchIntegrity_Export => "Exporter…";
    public string BatchIntegrity_Start => "Démarrer";
    public string BatchIntegrity_OpenSelected => "Ouvrir dans la vérification de fichier";
    public string BatchIntegrity_MoveSelected => "Déplacer…";
    public string BatchIntegrity_DeleteSelected => "Supprimer du disque…";
    public string BatchIntegrity_DeleteButton => "Supprimer";
    public string BatchIntegrity_DeleteConfirm => "Supprimer définitivement {0:N0} fichier(s) du disque ?";
    public string BatchIntegrity_DeleteResult => "Supprimés : {0:N0} · Échecs : {1:N0}";
    public string BatchIntegrity_MoveValid => "Déplacer les fichiers valides…";
    public string BatchIntegrity_SelectMoveDestination => "Sélectionner la destination des fichiers valides";
    public string BatchIntegrity_Moving => "Déplacement";
    public string BatchIntegrity_Moved => "Déplacé";
    public string BatchIntegrity_MoveResult => "{0:N0}/{1:N0} fichiers déplacés · {2:N0} erreurs";
    public string BatchIntegrity_MoveCancelled => "Déplacement annulé";
    public string MenuItem_Options => "Options";
    public string MenuItem_Settings => "Paramètres";
    public string MenuItem_ReloadKeys => "Recharger les clés";
    public string MenuItem_OpenTitleWebPage => "Ouvrir la page Web du titre...";
    public string MenuItem_ShowRenameToolWindow => "Outil de renommage...";

    public string Packages_Title => "Fichier a contenus multiples";
    public string DisplayVersion => "Version affichée";
    public string Presentation_Title => "Présentation";
    public string ToolTip_AvailableLanguages => "Le titre, l'éditeur et l'icône peuvent changer selon la langue sélectionnée.";
    public string AvailableLanguages => "Langues";
    public string AppTitle => "Titre";
    public string Publisher => "Editeur";
    public string Security_Title => "Sécurité du programme";
    public string Security_Level => "Évaluation";
    public string Security_FileSystemPermissions => "Autorisations du système de fichiers";
    public string Security_AcidSignature => "Signature ACID";
    public string Security_Safe => "Sûr";
    public string Security_Unsafe => "Non sûr";
    public string Security_Dangerous => "Dangereux";
    public string Security_Unavailable => "Indisponible";
    public string Security_Details => "Services autorisés ({0}) : {1}";

    public string Lng_AmericanEnglish => "Americain";
    public string Lng_BritishEnglish => "Anglais";
    public string Lng_CanadianFrench => "Canadien";
    public string Lng_Dutch => "Allemand";
    public string Lng_French => "Français";
    public string Lng_German => "Germain";
    public string Lng_Italian => "Italien";
    public string Lng_Japanese => "Japonais";
    public string Lng_Korean => "Koréen";
    public string Lng_LatinAmericanSpanish => "Amérique Latine";
    public string Lng_Portuguese => "Portuguais";
    public string Lng_Russian => "Russe";
    public string Lng_SimplifiedChinese => "Chinois Simplifié";
    public string Lng_Spanish => "Espagnol";
    public string Lng_TraditionalChinese => "Chinois Traditionnel";
    public string Lng_BrazilianPortuguese => "Brésilien Portugais";
    public string Lng_Unknown => "Inconnue";

    public string SettingsView_Title => "Paramètres";
    public string SettingsView_Button_Apply => "Appliquer";
    public string SettingsView_Button_Cancel => "Annuler";
    public string SettingsView_Button_Reset => "Réinitialiser";
    public string SettingsView_GroupBoxKeys => "Clés";
    public string SettingsView_Title_KeysEffectiveFilePath => "Chemin effectif";
    public string SettingsView_Title_KeysCustomFilePath => "Chemin personnalisé";
    public string SettingsView_Title_KeysDownloadUrl => "URL de téléchargement";
    public string KeysValidation_MissingFile => "Aucun fichier trouvé.";
    public string KeysValidation_ValidEntries => "Valide ({0} entrées).";
    public string KeysValidation_MissingMasterKeys => "Clés principales manquantes : {0}.";
    public string CnmtOverview_BaseTitleId => "ID du titre de base";
    public string CnmtOverview_MasterKey => "Clé principale requise";
    public string CnmtOverview_MinimumApplicationVersion => "Version minimale de l'application (DLC)";
    public string CnmtOverview_Distribution => "Distribution";
    public string KeysValidation_InvalidMasterKeys => "Clés principales non valides : {0}.";
    public string KeysValidation_InvalidLines => "Lignes mal formées : {0}.";
    public string KeysValidation_EmptyFile => "Le fichier ne contient aucune entrée valide.";
    public string KeysValidation_FirmwareEstimate => "Révision valide la plus élevée : {0} — prend en charge les contenus jusqu'au firmware {1}.";
    public string KeysValidation_UnsupportedMasterKeys => "Nouvelle révision de clé principale détectée : {0}. Cette version du programme ne peut pas encore la valider ni l'associer à un firmware ; une mise à jour est nécessaire.";
    public string SettingsView_ToolTip_Keys => """
                                               Les clés sont obligatoires pour pouvoir ouvrir des fichiers Nintendo Switch chiffrés (XCI, NSP, ...).
                                               Chaque fichier Nintendo Switch officiel est chiffré avec des clés spéciques à la version du firmware pour lequel il a été construit.

                                               Afin de pouvoir ouvrir n'importe quel fichier sans erreur, veuillez vous assurer de toujours posséder un fichier "prod.keys" contenant l'ensemble de toutes les clés de tous les firmwares existants.

                                               Les fichiers de clé doivent contenir une clé par ligne, sous la forme «NOM_CLE = VALEUR_HEXADECIMAL»."
                                               """ + "\n\n" + Keys_CopyToSwitchHelp;

    public string SettingsView_ToolTip_ProdKeys => """
                                                   Ce fichier contient les clés communes à toutes les consoles Switch. Ce fichier est requis pour ouvrir les contenus chiffrés.
                                                   Le programme cherchera la présence du fichier dans l'ordre suivant:
                                                       1. le chemin défini par ce paramètre
                                                       2. le répertoire courant du programme
                                                       3. le dossier «%UserProfile%\\.switch»

                                                   Les fichiers de clés sont téléchargés uniquement avec les boutons de téléchargement de l’onglet Clés.
                                                   Aucune clé n’est téléchargée automatiquement au démarrage.
                                                   """;

    public string SettingsView_ToolTip_TitleKeys => """
                                                    Vous pouvez optionnellement spécifier un fichier contenant les clés spécifiques de certains jeux.
                                                    Le programme cherchera la présence du fichier dans l'ordre suivant:
                                                        1. le chemin défini par ce paramètre
                                                        2. le répertoire courant du programme
                                                        3. le dossier «%UserProfile%\\.switch»

                                                    Les fichiers de clés sont téléchargés uniquement avec les boutons de téléchargement de l’onglet Clés.
                                                    Aucune clé n’est téléchargée automatiquement au démarrage.
                                                    """;

    public string SettingsView_LogFileRetention => "Conserver les journaux (1–100 lancements)";
    public string SettingsView_LogLevel => "Niveau de log";
    public string SettingsView_ToolTip_LogLevel => "Le niveau de log indique à partir de quel niveau les messages sont logués.";
    public string SettingsView_CheckBox_AlwaysReloadKeysBeforeOpen => "Toujours recharger les clés avant l'ouverture d'un fichier";
    public string SettingsView_CheckBox_InjectTicketKeys => "Injecter les clés depuis les fichiers ticket (*.tik)";
    public string SettingsView_Title_Language => "Langue";
    public string SettingsView_Title_Theme => "Thème";
    public string SettingsView_Title_NczOptions => "Paramètres NSZ/XCZ";
    public string SettingsView_ToolTip_NczBlockLessCompression => """
                                                                  Les fichiers NSZ ou XCZ sont composés de fichiers NCZ qui sont des fichiers NCA compressés.
                                                                  Les fichiers NCZ peuvent être compressés sans utiliser la méthode de compression par bloc, ce qui rend impossible les accès en lecture aléatoire de façon efficace.
                                                                  Ainsi, si le fichier est volumineux et qu'il faut lire une petite partie vers la fin, il sera nécessaire de décompresser tout le flux jusqu'à atteindre la partie souhaitée.
                                                                  Les gros fichiers peuvent donc prendre beaucoup de temps avant d'être ouverts.
                                                                  Privilégiez l'utilisation de la compression par bloc pour les fichiers volumineux.
                                                                  Notez que si vous choisissez de ne pas permettre l'ouverture des fichiers compressés sans bloc, cela n'affectera pas les fonctionnalités de contrôle d'intégrité.
                                                                  """;

    public string SettingsView_CheckBox_NczOpenBlocklessCompression => "Ouvrir les NCZ compressés sans bloc";
    public string SettingsView_Title_Integrity => "Intégrité";
    public string SettingsView_CheckBox_IgnoreMissingDeltaFragments => "Ignorer les fragments de delta manquants";
    public string SettingsView_ToolTip_IgnoreMissingDeltaFragments => $"""
                                                                       Les fichiers de patch peuvent contenir des fichiers de mise à jour incrémentielle (connu sous le nom de {ContentType.DeltaFragment}).
                                                                       Ces fragments ne sont pas obligatoires pour mettre à jour une application, et sont parfois retirés volontairement.
                                                                       Cochez cette option si vous voulez ignorer les {ContentType.DeltaFragment} absents lors de la vérification de l'intégrité.
                                                                       """;

    public string SettingsView_Miscellaneous => "Divers";
    public string SettingsView_ToolTip_OpenKeysLocation => "Ouvrir l'emplacement du fichier de clés.";
    public string SettingsView_ToolTip_BrowseKeys => "Parcourir...";
    public string SettingsView_ToolTip_DownloadKeys => "Télécharger à partir de l'URL spécifiée.";

    public string BrowseKeysFile_ProdTitle => "Sélectionnez les clés \"prod\"";
    public string BrowseKeysFile_TitleTitle => "Sélectionnez les clés \"title\"";
    public string BrowseKeysFile_Filter => "Fichier de clés (*.keys)|*.keys|Paquets de jeux Switch (*.nsp;*.nsz;*.xci;*.xcz)|*.nsp;*.nsz;*.xci;*.xcz|Archives (*.zip;*.7z)|*.zip;*.7z|Fichiers de contenu Switch (*.nca)|*.nca|Images NAND et dumps fractionnés (*.bin;*.img;*.00)|*.bin;*.img;*.00|Tous les fichiers (*.*)|*.*";

    public string SuspiciousFileExtension => "L'extension du fichier «{0}» semble invalide, «{1}» ou «{2}» était attendu.";
    public string DragMeAFile => "Glisse moi un petit fichier supporté par ici :)";
    public string MultipleFilesDragAndDropNotSupported => "L'ouverture de plusieurs fichiers n'est pas supportée, seul le premier sera ouvert.";

    public string CnmtOverview_Title => "Informations du package";
    public string CnmtOverview_TitleId => "ID du titre";
    public string CnmtOverview_ContentType => "Type";
    public string CnmtOverview_TitleVersion => "Version";
    public string CnmtOverview_MinimumSystemVersion => "Version minimum du système";
    public string CnmtOverview_BuildID => "Build ID";
    public string CnmtOverview_BuildID_NotAvailableBecauseSectionIsSparse => "Non disponible (contenu dispersé)";
    public string CnmtOverview_IsDemo => "Démo";

    public string ContextMenu_SaveImage => "Sauvegarder...";
    public string CopyTitleImageError => "Echec de copie du fichier image: {0}";
    public string SaveTitleImageError => "Echec de sauvegarde du fichier image: {0}";

    public string SaveDialog_Title => "Sauvegarder sous";
    public string SaveDialog_ImageFilter => "Image";
    public string SaveDialog_AnyFileFilter => "Fichier";
    public string SaveFile_Error => "Echec de sauvegarde du fichier: {0}";

    public string ContextMenu_CopyImage => "Copier";

    public string TabOverview => "Aperçu";
    public string TabContent => "Contenu";
    public string GroupBoxStructure => "Structure";
    public string GroupBoxProperties => "Propriétés";

    public string ContextMenu_ShowItemErrors => "Montrer les erreurs...";
    public string ContextMenu_SaveSectionItem => "Sauvegarder le contenu de la section...";
    public string ContextMenu_SaveDirectoryItem => "Sauvegarder le répertoire...";
    public string ContextMenu_SaveFileItem => "Sauvegarder le fichier...";
    public string ContextMenu_SavePartitionFileItem => "Sauvegarder le fichier de partition...";
    public string ContextMenu_SaveNcaFileRaw => "Sauvegarder le NCA brute...";
    public string ContextMenu_SaveNcaFilePlaintext => "Sauvegarder le NCA déchiffré...";

    public string SettingsLoadingError => "Echec du chargment des paramètres: {0}";
    public string SettingsSavingError => "Echec de sauvegarde des paramètres: {0}";

    public string LoadingError_DiskFull => "Espace disque insuffisant pour charger ou extraire le fichier. Libérez de la place sur le lecteur du dossier temporaire, puis réessayez. Le chargement a été arrêté.";
    public string LoadingError_Failed => "Echec de chargement du fichier «{0}»: {1}";
    public string LoadingError_FailedToCheckIfXciPartitionExists => "Echec de vérification de l'existence de la partition XCI: {0}";
    public string LoadingError_FailedToOpenXciPartition => "Echec d'ouverture de la partition XCI: {0}";
    public string LoadingError_FailedToLoadXciContent => "Echec de chargement du contenu du XCI: {0}";
    public string LoadingError_FailedToOpenPartitionFile => "Echec d'ouverture du fichier de partition: {0}";
    public string LoadingError_FailedToLoadNcaFile => "Echec de chargement du fichier NCA: {0}";
    public string LoadingError_FailedToLoadPartitionFileSystemContent => "Echec du chargement du contenu du fichier de partition système: {0}";
    public string LoadingError_FailedToCheckIfSectionCanBeOpened => "Echec de vérification de la possibilité d'ouverture de la section: {0}";
    public string LoadingError_FailedToOpenNcaSectionFileSystem => "Echec d'ouverture du contenu de la section «{0}» du NCA: {1}";
    public string LoadingError_FailedToLoadSectionContent => "Echec de chargement du contenu de la section: {0}";
    public string LoadingError_FailedToGetFileSystemDirectoryEntries => "Echec de récupération des entrées «répertoire» du système de fichier: {0}";
    public string LoadingError_FailedToOpenNacpFile => "Echec d'ouverture du fichier NACP: {0}";
    public string LoadingError_FailedToLoadNacpFile => "Echec de chargement du fichier NACP: {0}";
    public string LoadingError_FailedToOpenCnmtFile => "Echec d'ouverture du fichier CNMT: {0}";
    public string LoadingError_FailedToLoadCnmtFile => "Echec de chargement du fichier CNMT: {0}";
    public string LoadingError_FailedToLoadNcaContent => "Echec de chargement du contenu du NCA: {0}";
    public string LoadingError_FailedToLoadDirectoryContent => "Echec de chargement du contenu du répertoire: {0}";
    public string LoadingError_FailedToLoadIcon_Log => "Echec de chargement de l'icône: {0}";
    public string LoadingError_NcaFileMissing_Log => "L'entrée NCA «{0}» de type «{1}» est manquante.";
    public string LoadingError_NoCnmtFound_Log => "Auncun CNMT trouvé!";
    public string LoadingError_NacpFileMissing_Log => "Fichier NACP «{0}» non trouvé!";
    public string LoadingError_NcaMissingSection_Log => "Le fichier NCA de type de contenu «{0}» ne contient pas la section de type «{0}».";
    public string LoadingError_MainFileMissing_Log => "Fichier «{0}» non trouvé!";
    public string LoadingError_IconMissing_Log => "Le fichier d'icône «{0}» est manquant.";
    public string LoadingError_XciSecurePartitionNotFound_Log => "Partition sécurisée XCI non trouvée!";
    public string LoadingError_FailedToGetNcaSectionFsHeader => "Echec de récupération de l'entête du système de fichier NCA pour la section «{0}»: {1}";
    public string LoadingError_FailedToOpenMainFile => "Echec d'ouverture du fichier Main: {0}";
    public string LoadingError_FailedToLoadMainFile => "Echec de chargement du fichier Main: {0}";
    public string LoadingError_FailedToOpenNpdmFile => "Echec d'ouverture de main.npdm : {0}";
    public string LoadingError_FailedToLoadNpdmFile => "Echec de l'analyse de main.npdm : {0}";
    public string LoadingError_FailedToLoadTicketFile => "Echec de chargement du fichier ticket: {0}";
    public string LoadingError_FailedToLoadTitleIdKey => "Echec de chargement de la clé du Title ID à partir du fichier ticket «{0}»: {1}";
    public string LoadingError_NczBlocklessCompressionDisabled => "L'ouverture de NCZ sans compression par bloc est désactivé dans les paramètres.";

    public string LoadingInfo_TitleIdKeySuccessfullyInjected => "La clé du Title ID «{0}={1}» trouvée dans le fichier ticket «{2}» a été ajoutée avec succès dans le trousseau de clés.";
    public string LoadingWarning_TitleIdKeyReplaced => "La clé du Title ID «{0}={1}» trouvée dans le fichier ticket «{2}» a été utilisée pour remplacer la clé existante «{0}={2}» du trousseau de clés.";
    public string LoadingDebug_TitleIdKeyAlreadyExists => "La clé du Title ID «{0}={1}» trouvée dans le fichier ticket «{2}» était déjà enregistrée dans le trousseau.";

    public string KeysFileUsed => "Fichier «{0}» utilisé: {1}";
    public string NoneKeysFile => "[aucun]";

    public string Status_DownloadingFile => "Téléchargement du fichier «{0}»...";
    public string Log_DownloadingFileFromUrl => "Téléchargement du fichier «{0}» à partir de l'URL «{1}»...";
    public string Log_FileSuccessfullyDownloaded => "Fichier «{0}» téléchargé avec succès.";
    public string Log_FailedToDownloadFileFromUrl => "Echec de téléchargement du fichier «{0}» à partir de l'URL «{1}»: {2}";

    public string ToolTip_PatchNumber => "Numéro de patch {0}";
    public string Log_OpeningFile => "=====> {0} <=====";
    public string MainModuleIdTooltip => "Egalement connu sous le nom de «Build ID» (ou BID).";
    public string ATaskIsAlreadyRunning => "Une tâche est déjà en cours...";
    public string FileInfo_Title => "Fichier";
    public string Title_FileInfo_FileType => "Type";
    public string Title_FileInfo_Compression => "Compression";
    public string SelectedContentVerification => "Vérification du contenu sélectionné";
    public string PackageIntegrity => "Intégrité du paquet";
    public string Title_FileInfo_Integrity => "Intégrité";
    public string ToolTip_NcasIntegrity => $"""
                                            La vérification de l'intégrité consiste à vérifier l'intégrité de chaque NCA (ou NCZ).

                                            Le résultat de l'intégrité peut être l'une des valeurs suivantes:
                                            - {NcasIntegrity_NoNca}: Aucun NCA trouvé.
                                            - {NcasIntegrity_Unchecked}: Intégrité non vérifiée.
                                            - {NcasIntegrity_InProgress}: Vérification de l'intégrité en cours.
                                            - {NcasIntegrity_Original}: Tous les NCAs sont originaux (signature et hash ok).
                                            - {NcasIntegrity_Incomplete}: Tous les NCAs sont originaux, mais certains sont manquants.
                                            - {NcasIntegrity_Modified}: Au moins un NCA est modifié (signature pas ok, mais hash ok).
                                            - {NcasIntegrity_Corrupted}: Au moins un NCA est corrompu (hash incorrect).
                                            - {NcasIntegrity_Error}: Une erreur est survenue pendant la vérification de l'intégrité.

                                            Le détail de chaque NCA analysé peut être trouvé dans l'onglet «Contenu».
                                            """;

    public string AvailableContents => "Contenus:";
    public string MultiContentPackageToolTip => "Le package contient plusieurs contenus («{0}» détecté).";

    public string NcasIntegrity_Error_NcaMissing => "L'intégrité du NCA «{0}» ne peut être vérifiée, NCA manquant.";
    public string NcasIntegrity_Error_Log => "Echec de vérification de l'intégrité des NCAs: {0}";
    public string NcaIntegrity_GetOriginalNcaError => "Echec de récupération du NCA original: {0}";
    public string NcaIntegrity_GetOriginalNcaError_Log => "Echec de récupération du NCA original à partir du NCA «{0}»: {1}";

    public string NcaHeaderSignature_Valid_Log => "La signature de l'entête du NCA «{0}» est valide.";
    public string NcaHeaderSignature_Invalid => "La vérification de la signature de l'entête du NCA a échoué avec le statut «{0}».";
    public string NcaHeaderSignature_Invalid_Log => "La vérification de la signature de l'entête du NCA «{0}» a échoué avec le statut «{1}».";
    public string NcaHeaderSignature_Error => "Echec de vérification de la signature de l'entête du NCA: {0}.";
    public string NcaHeaderSignature_Error_log => "Echec de vérification de la signature de l'entête du NCA «{0}»: {1}";

    public string NcaHash_VerificationStart_Log => ">>> La vérification du hash des NCAs débute...";
    public string NcaHash_VerificationEnd_Log => ">>> La vérification du hash des NCAs est terminée.";
    public string NcaHash_NcaItem_CantExtractHashFromName => "Echec d'extraction du hash attendu à partir du nom du NCA.";
    public string NcaHash_CantExtractHashFromName_Log => "Echec d'extraction du hash attendu à partir du nom du NCA «{0}».";
    public string NcaHash_Valid_Log => "Le hash du NCA «{0}» est valide.";
    public string NcaHash_NcaItem_Invalid => "Hash non valide.";
    public string NcaHash_Invalid_Log => "Le hash du NCA «{0}» n'est pas valide.";
    public string NcaHash_NcaItem_Exception => "Echec de vérification du hash: {0}";
    public string NcaHash_Exception_Log => "Echec de vérification du hash du NCA «{0}»: {1}";
    public string NcaHash_ProgressText => "Hashage du NCA {0}/{1}...";

    public string CancelAction => "Annuler";
    public string Status_Ready => "Prêt.";
    public string LoadingFile_PleaseWait => "Chargement, veuillez patienter...";

    public string NcasIntegrity_NoNca => "Aucun NCA";
    public string NcasIntegrity_Unchecked => "Non vérifié";
    public string NcasIntegrity_InProgress => "En cours";
    public string NcasIntegrity_Original => "Original";
    public string NcasIntegrity_Incomplete => "Incomplet";
    public string NcasIntegrity_Modified => "Modifié";
    public string NcasIntegrity_Corrupted => "Corrompu";
    public string NcasIntegrity_Error => "Erreur";
    public string NcasIntegrity_Unknown => "Inconnu";

    public string Status_SavingFile => "Sauvegarde du fichier «{0}»...";

    public string KeysLoading_Starting_Log => ">>> Chargement des clés...";
    public string KeysLoading_Successful_Log => ">>> Clés chargées avec succès.";
    public string KeysLoading_UnusedKey_Log => "Information : la clé supplémentaire «{0}» n’est pas utilisée par cette version du programme.";
    public string KeysLoading_Error => "Echec de chargement des clés: {0}.";
    public string WarnNoProdKeysFileFound => "Aucun fichier «prod.keys» trouvé.";
    public string InvalidSetting_KeysFileNotFound => "Le fichier de clé «{0}» défini dans les paramètres n'existe pas.";
    public string InvalidSetting_BufferSizeInvalid => "La taille du buffer «{0}» défini dans les paramètres n'est pas valide, la valeur doit être strictement supérieure à 0.";
    public string InvalidSetting_LanguageNotFound => "La langue «{0}» définie dans les paramètres n'existe pas.";

    public string ToolTip_KeyMissing => "La clé «{0}» de type «{1}» est manquante.";

    public string MenuItem_CopyTextToClipboard => "Copier";
    public string ContextMenu_OpenFileLocation => "Ouvrir l'emplacement...";
    public string Log_ClearView => "Effacer l’affichage";
    public string OpenFileLocation_Failed_Log => "Echec d'ouverture de l'emplacement du fichier «{0}»: {1}";
    public string SettingsView_TitlePageUrl => "URL du titre";
    public string SettingsView_TitleInfoApiUrl => "URL de l’API des titres";
    public string SettingsView_TitleInfoProvider => "Source des noms de titres";
    public string SettingsView_TitleDbRepository => "Source de TitleDB";
    public string SettingsView_TitleDbRegion => "Région / langue TitleDB";
    public string SettingsView_TitleDbCacheTip => "TitleDB est conservée localement et actualisée chaque jour. Le cache reste disponible en cas de panne. Les titres manquants sont aussi recherchés dans US.en.";
    public string BatchIntegrity_FileType => "Type de fichier";
    public string BatchIntegrity_PackageType => "Type de paquet";
    public string BatchIntegrity_ShowOnlyErrors => "Afficher uniquement les fichiers défectueux";
    public string OpenTitleWebPage_Failed => "Echec d'ouverture de la page Web: {0}";

    public string Log_DownloadFileCanceled => "Téléchargement annulé.";
    public string Log_SaveToDirCanceled => "Sauvegarde du répertoire annulé.";
    public string Log_SaveFileCanceled => "Sauvegarde du fichier annulé.";
    public string Log_SaveStorageCanceled => "Sauvegarde du stockage annulé.";
    public string Log_NcasIntegrityCanceled => "Intégrité des NCAs annulé.";

    public string RenamingTool_TargetDirectory => "Dossier cible (vide = dossier actuel)";
    public string RenamingTool_FolderTip => "Utilisez / pour les dossiers, par exemple DLC/{WTitle}.{Ext:L}.";
    public string RenamingTool_OldName => "Ancien nom";
    public string RenamingTool_NewName => "Nouveau nom";
    public string RenamingTool_StatusError => "Erreur";
    public string RenamingTool_StatusUnchanged => "Inchangé";
    public string RenamingTool_StatusSimulation => "Simulation";
    public string RenamingTool_StatusRenamed => "Renommé";
    public string RenamingTool_BatchResult => "{0:N0}/{1:N0} fichiers renommés · {2:N0} erreurs";
    public string RenamingTool_WindowTitle => "Outil de renommage";
    public string Naming_Manual => "Manuel";
    public string Naming_Edit => "Modifier…";
    public string Naming_Variables => "Variables disponibles";
    public string Naming_AllowedVariables => "Variables autorisées pour ce modèle :";
    public string RenamingTool_Patterns => "Patterns";
    public string RenamingTool_ApplicationPattern => "Pattern d'application";
    public string RenamingTool_PatchPattern => "Pattern de patch";
    public string RenamingTool_AddonPattern => "Pattern d'add-on";
    public string RenamingTool_SuperPattern => "Paquets combinés (SuperNSP / SuperXCI)";
    public string RenamingTool_MultiPattern => "Paquets multijeux / collections de DLC";
    public string RenamingTool_ToolTip_MultiPattern => "Pour plusieurs jeux ou collections de DLC seuls. Variables : GameCount, UpdateCount, DlcCount et Ext. Exemple : MultiPaket (2G+3U+5D).nsz";
    public string RenamingTool_ToolTip_SuperPattern => "Pour un jeu avec jeu de base et/ou mises à jour et DLC facultatifs. Les jeux différents et collections de DLC seuls utilisent le modèle Multi.";
    public string RenamingTool_InputPath => "Chemin d'entrée";
    public string RenamingTool_FileFilters => "Filtres";
    public string RenamingTool_ToolTip_Patterns =>
        $$"""
         Dossier cible et sous-dossiers:
           Un dossier cible vide utilise le dossier actuel du fichier.
           Séparez les sous-dossiers par /, par exemple:
             DLC/{WTitle}.{Ext:L}
             {WAppTitle}/DLC/{WTitle}.{Ext:L}
           Utilisez uniquement des dossiers relatifs, sans chemin absolu ni .. .
           La simulation affiche les chemins complets sans créer de dossiers.
           Le renommage crée les dossiers manquants sans écraser les fichiers.

         Syntaxe d'un mot clé:
            {<MotClé>[:<Format>]}

         Le format est facultatif, et peut valoir:
            - U: Majuscule
            - L: Minuscule

         Exemples:
            {Title} => Le titre original
            {Title:U} => Le titre en majuscule

         Liste des mots clés:
           GameCount = nombre de jeux de base (G), UpdateCount = nombre de mises à jour (U), DlcCount = nombre de DLC (D). PackageVerNum = version maximale du jeu/des mises à jour, sans les versions des DLC.

           • TitleId:
              - L'id du contenu.
           • AppId:
              - L'id de l'{{nameof(ContentMetaType.Application)}} correspondante (pour des contenus de type {{nameof(ContentMetaType.Application)}}, cette valeur est égale à {TitleId}).
           • PatchId:
              - Si le contenu est une {{nameof(ContentMetaType.Application)}}, cette valeur est égale à l'id du contenu de {{nameof(ContentMetaType.Patch)}} correspondant, sinon zéro.
           • PatchNum:
              - Si le contenu est une {{nameof(ContentMetaType.Application)}}, cette valeur vaut généralement 0.
              - Si le contenu est un {{nameof(ContentMetaType.Patch)}}, cette valeur correspond au numéro du patch.
              - Si le contenu est un {{nameof(ContentMetaType.AddOnContent)}}, cette valeur correspond au numéro de patch de l'add-on.
           • Title:
              - Le premier titre parmi la liste des titres définis.
              - Cette valeur n'existe que pour des contenus de type {{nameof(ContentMetaType.Application)}} ou {{nameof(ContentMetaType.Patch)}}, mais pas pour des contenus de type {{nameof(ContentMetaType.AddOnContent)}}.
           • Ext:
              - L'extension correspondant au type de fichier détecté.
           • VerNum:
              - Le numéro de version du contenu.
           • VerDsp:
              - La version affichée.
           • WTitle:
              - Le titre du contenu récupéré depuis Internet.
           • WAppTitle:
              - Le titre de l'{{nameof(ContentMetaType.Application)}} correspondante, récupéré depuis Internet.

         Utilisez \{ ou \} pour écrire littéralement les caractères { ou }.
         """;

    public string RenamingTool_ToolTip_BasePattern => $"Le pattern à utiliser pour des contenus de type {nameof(ContentMetaType.Application)}.";
    public string RenamingTool_ToolTip_PatchPattern => $"Le pattern à utiliser pour des contenus de type {nameof(ContentMetaType.Patch)}.";
    public string RenamingTool_ToolTip_AddonPattern => $"Le pattern à utiliser pour des contenus de type {nameof(ContentMetaType.AddOnContent)}.";
    public string RenamingTool_Button_Cancel => "Annuler";
    public string RenamingTool_Button_Rename => "Renommer";
    public string RenamingTool_GroupBoxInput => "Entrée";
    public string RenamingTool_GroupBoxNamingSettings => "Paramètres de nommage";
    public string RenamingTool_BrowseDirTitle => "Sélectionnez un répertoire";
    public string RenamingTool_GroupBoxOutput => "Sortie";
    public string RenamingTool_Miscellaneous => "Remplacer les caractères interdits";
    public string RenamingTool_InvalidWindowsCharReplacement => "Remplacer les caractères Windows non autorisés avec";
    public string RenamingTool_ReplaceWhiteSpaceChars => "Remplacer les espaces blancs";
    public string RenamingTool_Whitespace => "Espaces blancs";
    public string RenamingTool_CompatibilityReplacements => "Compatibilité avec les anciens programmes";
    public string RenamingTool_DuplicateDestination => "Plusieurs fichiers ont le même chemin de destination.";
    public string RenamingTool_DestinationExists => "Un fichier ou un dossier existe déjà à cet emplacement.";
    public string RenamingTool_ReplacementSymbolsTip => "∅ = supprimer le caractère, ␣ = espace";
    public string RenamingTool_ReplaceWhiteSpaceCharsWith => "Remplacer les espaces blancs avec";
    public string RenamingTool_Simulation => "Simulation";
    public string RenamingTool_AutoCloseOpenedFile => "Fermer automatiquement le fichier ouvert";
    public string RenamingTool_IncludeSubDirectories => "Inclure les sous répertoires";
    public string RenamingTool_ContentTypeNotSupported => "Type de contenu «{0}» non supporté.";
    public string RenamingTool_SuperPackageNotSupported => "Types de contenu non pris en charge dans le paquet combiné.";
    public string RenamingTool_LogNbFilesToRename => ">>> {0} fichier(s) à renommer...";

    public string RenamingTool_LogSimulationMode => "[SIMULATION] ";
    public string RenamingTool_LogFileRenamed => $"• {{0}}Ficher renommé de{Environment.NewLine}\t«{{1}}» à{Environment.NewLine}\t«{{2}}».";
    public string RenamingTool_LogFileAlreadyNamedProperly => "• {0}«{1}» déjà nommé correctement.";
    public string RenamingTool_LogFailedToRenameFile => "• {0}«{1}»Echec de renommage: {2}";
    public string RenamingTool_LogRenamingFailed => "Echec de renommage: {0}";
    public string RenamingTool_BadInvalidFileNameCharReplacement => "La chaine de remplacement «{0}» (caractères interdits dans les noms de fichiers), ne peut contenir le caractère interdit «{1}».";

    public string Exception_UnexpectedDelimiter => "Délimiteur {0} non attendu à la position {1}, utilisez {2}{0} à la place.";
    public string Exception_EndDelimiterMissing => "Le délimiteur de fin {0} est manquant.";
    public string FileRenaming_PatternKeywordUnknown => "Mot clé «{0}» inconnu, liste des mots clés autorisés: «{1}».";
    public string FileRenaming_EmptyPatternNotAllowed => "La pattern ne peut être vide.";
    public string FileRenaming_PatternKeywordNotAllowed => "Le mot clé «{0}» n'est pas autorisé pour les patterns de type «{1}».";
    public string FileRenaming_StringOperatorUnknown => "L'opérateur «{0}» n'est pas reconnu, les opérateurs autorisés sont «{1}».";
    public string FileRenaming_EmptyDirectoryNotAllowed => "Le répertoire d'entrée ne peut être vide.";
    public string Window_Tip_Title => "Astuce";
    public string Nsz_Installed => "Plugin NSZ installé";
    public string Nsz_CustomExecutable => "Exécutable personnalisé";
    public string Settings_AutoVerifyBatchDrop => "Fichiers déposés en mode lot";
    public string Settings_AutoVerifyBatchDropTip => "Concerne plusieurs fichiers, dossiers, sélections mixtes et les fichiers individuels déposés dans l’onglet de lot. Charge les fichiers et vérifie leur intégrité. La vérification peut être annulée.";
    public string Settings_AutoVerifyProgram => "Fichiers ouverts dans le programme";
    public string Settings_AutoVerifyProgramTip => "Concerne Ouvrir un fichier et les fichiers individuels déposés par glisser-déposer. La vérification démarre après le chargement et peut être annulée. Les lots et l’historique gardent leur fonctionnement.";
    public string Settings_AutoVerifyWindows => "Fichiers ouverts depuis Windows";
    public string Settings_AutoVerifyWindowsTip => "Concerne le double-clic, Ouvrir avec et un chemin de fichier fourni au démarrage. Ce réglage est indépendant de l’ouverture dans le programme.";
    public string Settings_GroupGeneral => "Général";
    public string Settings_GroupHistory => "Historique";
    public string Settings_GroupTitleInfo => "Informations des titres";
    public string Settings_GroupLogging => "Journalisation";
    public string Settings_AutoVerifyTitle => "Vérification automatique de l’intégrité";
    public string BatchHistory_RetentionTip => "La limite modifie immédiatement l’affichage. À la prochaine sauvegarde d’un lot, seules les entrées les plus récentes sont conservées dans cette limite. Les fichiers vérifiés ne sont pas supprimés.";
    public string Settings_Program => "Programme";
    public string Nsz_PhaseSource => "Vérifier la source";
    public string Nsz_PhaseLayout => "Vérification et correction des partitions XCZ…";
    public string Nsz_PhaseOutput => "Vérifier le résultat";
    public string Nsz_PhasePublish => "Enregistrer le résultat";
    public string Batch_IncludeArchives => "Inclure ZIP / 7z";
    public string Batch_Scan => "Analyser les fichiers";
    public string Batch_VerifyAll => "Vérifier tous les fichiers";
    public string File_SaveBackupSuspected => "Sauvegarde de jeu (supposée)";
    public string Mtp_Title => "MTP";
    public string Mtp_General => "MTP générique";
    public string Mtp_MemoryBuffer => "Tampon de lecture RAM (1 Mio par fichier)";
    public string Mtp_Tip => "Connectez la Switch par USB et activez MTP dans Sphaira. Ouvrez l’appareil puis sélectionnez microSD, Contents, un fichier ou un dossier. Les contenus compatibles sont copiés vers le cache choisi. La Switch reste inchangée. Les contenus SD nécessitent les clés correspondantes.";
    public string Mtp_Devices => "Actualiser les appareils";
    public string Mtp_Select => "Utiliser la sélection";
    public string Mtp_SelectContent => "Sélectionnez un fichier ou dossier de contenu sur l’appareil.";
    public string Mtp_Listing => "MTP : lecture du dossier…";
    public string Mtp_NoFiles => "Aucun fichier compatible dans cette sélection.";
    public string Mtp_NoDevice => "Aucune entrée. Vérifiez la connexion MTP ou actualisez les appareils.";
    public string Mtp_Copying => "MTP : copie {0} — fichier {1}/{2} — {3:N0}/{4:N0} octets";
    public string Mtp_Cache => "Cache pour la copie locale";
    public string Archive_Reading => "Lecture de l’archive : {0}";
    public string Archive_Extracting => "Extraction / copie : {0} — fichier {1}/{2} — {3:N0}/{4:N0} octets";
    public string Batch_GroupFiles => "Regrouper par dossier / archive";
    public string Batch_MultiPackageDetails => "Afficher ou masquer les paquets inclus";
    public string File_SaveBackup => "Sauvegarde de jeu";
    public string File_MissingKeysHeader => "Clés manquantes";
    public string File_MissingTitleKeysHeading => "Clés de titre manquantes (ticket / title.keys)";
    public string File_MissingTitleKeyEntry => "Clé de titre manquante · Rights ID : {0}";
    public string File_MissingTitleKeysHelp => "Les clés de titre correspondent au Rights ID indiqué et proviennent du ticket (.tik) correspondant ou de title.keys. Une master key plus récente dans prod.keys ne les remplace pas. Vérifiez le ticket et, si nécessaire, activez l’injection des clés des tickets.";
    public string File_MissingSystemKeysHelp => "Pour les clés système ou console manquantes, vérifiez les noms indiqués dans les fichiers utilisés (par exemple prod.keys). Une révision élevée de master key ne garantit pas la présence de chaque clé requise.";
    public string File_MissingKeys => "Des clés requises manquent. Certains contenus ne peuvent pas être entièrement lus.";
    public string File_CopyMissingKeys => "Copier les noms des clés manquantes";
    public string Keys_ProgramFolder => "Dossier du programme";
    public string Keys_SharedFolder => "Profil utilisateur (.switch)";
    public string Keys_InUse => "Utilisé";
    public string Keys_DownloadAll => "Télécharger les clés";
    public string Keys_DownloadHost => "IP / nom d’hôte du téléchargement";
    public string Keys_DownloadHostTip => "{IP} dans les URL est remplacé par cette adresse. Destination : chemin personnalisé si défini, sinon dossier du programme.";
    public string Keys_CopyToSwitchHelp => $@"Facultatif : copie les fichiers prod.keys et, si disponible, title.keys actuellement utilisés dans %USERPROFILE%\.switch. Les programmes et autres installations de {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} qui prennent en charge cet emplacement partagé peuvent les utiliser. Une installation portable peut conserver ses clés dans son propre dossier ; une copie supplémentaire ne permet aucun déchiffrement supplémentaire. Les originaux sont conservés. Les modifications ultérieures ne sont pas synchronisées automatiquement. Une confirmation est demandée avant de remplacer les fichiers existants.";
    public string Keys_CopyToSwitch => @"Copier les clés actuelles vers %USERPROFILE%\.switch";
    public string Keys_ReplaceShared => "Remplacer les clés existantes ? Les fichiers sources seront conservés.";
    public string Keys_SharedCopied => "Clés disponibles dans le dossier partagé .switch.";
    public string Batch_ScanAndVerify => "Analyser les fichiers et vérifier leur intégrité";
    public string Mtp_Direct => "Lecture directe (expérimentale ; sinon cache local)";
    public string Mtp_DirectTip => "Sans copie préalable pour NSP/NSZ, XCI/XCZ et NCA individuels. Windows peut utiliser un cache interne ; les déplacements peuvent être longs et non annulables. Utilisez le cache local pour archives, NAND et structures SD.";
    public string Mtp_DirectUnsupported => "Cette sélection nécessite le cache local (archive, NAND ou NCA fractionné). Désactivez la lecture directe.";
    public string SdBatch_Title => "SD Switch : zones de vérification par lot";
    public string SdBatch_Enable => "Vérifier uniquement les zones sélectionnées";
    public string SdBatch_Tip => "Lors de l’ouverture de toute la carte SD Switch, y compris via MTP. Les zones désélectionnées sont ignorées et non copiées via MTP. Les fichiers ou sous-dossiers ouverts séparément restent vérifiables.";
    public string SdBatch_Custom => "Zones personnalisées (un chemin par ligne)";
    public string SdBatch_CustomTip => "En plus des cases. Dossiers ou fichiers relatifs à la racine SD, par ex. /atmosphere, /backup/saves ou /apps/tool.nro. Supprimez une ligne pour retirer un chemin. Aucun lecteur, joker ou .. autorisé.";
    public string SdBatch_InvalidPath => "Chemin SD invalide :";
    public string SdBatch_SourceAuto => "Détection automatique";
    public string SdBatch_SourceFolder => "Dossier normal";
    public string SdBatch_SourceSd => "SD Switch";
    public string SdBatch_SourceTip => "Type de source par lot, aussi via MTP. Auto détecte Nintendo, emuMMC ou hbmenu.nro à la racine. SD Switch applique le filtre SD quel que soit le contenu. Dossier normal ignore le filtre SD. Activez le filtre dans les paramètres.";
    public string Nand_DriveRefresh => "Actualiser les lecteurs";
    public string Nand_DriveAccessDenied => $"Le disque a été détecté, mais Windows refuse la lecture. Lancez {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} en administrateur et sélectionnez à nouveau le disque. Accès en lecture seule.";
    public string Associations_Title => "Associations de fichiers Windows";
    public string Associations_Remove => "Supprimer les associations";
    public string Associations_Removed => $"L’enregistrement des associations de {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} a été supprimé. S’il était l’application par défaut, choisissez une autre application via Ouvrir avec dans Windows. Les menus de l’Explorateur se suppriment séparément.";
    public string Explorer_Title => "Menu contextuel de l’Explorateur";
    public string Explorer_Tip => "Actions File et Batch : ouvrir sans hachage ou vérifier avec hachage. Plusieurs fichiers ou dossiers : Batch uniquement. Fonctionne application fermée. Menu classique par utilisateur sans administrateur. Sous Windows 11 : Afficher plus d’options. Réajouter après un déplacement. Effet immédiat.";
    public string Explorer_AddClassic => "Ajouter / actualiser le menu classique";
    public string Explorer_RemoveClassic => "Supprimer le menu classique";
    public string Explorer_ModernTip => "Télécharge le paquet Explorer adapté depuis GitHub et vérifie sa version séparément du programme. Confirmez le certificat et les droits administrateur la première fois. Windows peut aussi afficher ce menu dans le menu classique ; aucun enregistrement classique supplémentaire ne sera créé. Les versions préliminaires suivent le réglage des mises à jour. Un MSIX local reste disponible pour une installation hors ligne.";
    public string Explorer_AddModern => "Installer / mettre à jour le menu moderne";
    public string Explorer_RemoveModern => "Supprimer le menu moderne";
    public string Explorer_Local => "Sélectionner un MSIX local…";
    public string Explorer_Trusting => "Confirmez le certificat dans la fenêtre ouverte.";
    public string Explorer_NoPackage => "Aucun paquet Explorer compatible dans les versions GitHub. Activez les mises à jour préliminaires si nécessaire ou sélectionnez un MSIX local.";
    public string Explorer_Done => "Intégration actualisée. Si le menu reste inchangé, redémarrez l’Explorateur ou Windows.";
    public string Associations_Register => $"Enregistrer {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)}";
    public string Associations_Tip => $"Identité distincte pour .nsp, .nsz, .xci, .xcz et .nro avec le chemin EXE actuel. Sélectionnez ensuite {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} dans Ouvrir avec → Choisir une autre application → Toujours. Réenregistrez après un déplacement. Effet immédiat.";
    public string Associations_Done => $"{(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} est enregistré pour .nsp, .nsz, .xci, .xcz et .nro. Choisissez-le par défaut via Ouvrir avec → Choisir une autre application → Toujours.";
    public string Home_PluginLaunchTitle => "Lancer les plugins directement";
    public string Home_PluginLaunchTip => "Ouvre le programme installé dans sa propre fenêtre.";
    public string Home_NandDescription => "Gérer NAND, partitions et sauvegardes";
    public string Home_NszDescription => "Compresser et décompresser les jeux";
    public string Home_LaunchExternal => "Ouvrir séparément ↗";
    public string Home_NandLaunchTip => "Lance NxNandManager avec les clés configurées. Disponible si installé et sans tâche en cours.";
    public string Home_NszLaunchTip => "Lance NSZ avec les prod.keys actifs. Nécessite une version GUI installée et aucune tâche en cours.";
}
