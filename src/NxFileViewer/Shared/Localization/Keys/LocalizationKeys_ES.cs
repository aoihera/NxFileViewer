using System;
using Emignatik.NxFileViewer.Utils.MVVM.Localization;
using LibHac.Ncm;

namespace Emignatik.NxFileViewer.Localization.Keys;

public class LocalizationKeys_ES : LocalizationKeysBase, ILocalizationKeys
{
    public string Batch_CopyArchiveMember => "Copiando desde el archivo: {0} · {1} / {2}";
    public string KeysValidation_ConsolePresent => "Claves de consola presentes (formato comprobado): {0}";
    public string KeysValidation_ConsoleMissing => "Faltan claves de consola: {0}";
    public string KeysValidation_ConsoleInvalid => "Claves de consola con formato no válido: {0}";
    public string Nand_DriveNotElevated => "NxFileViewer se está ejecutando sin permisos de administrador. Si Windows deniega el acceso a un disco físico, vuelve a iniciar el programa con «Ejecutar como administrador».";
    public string BatchPackages_ExpandAll => "Expandir todos los paquetes múltiples";
    public string Features_Nup => "Compatibilidad con NUP (experimental)";
    public string Features_NupDisabled => "La compatibilidad con NUP está desactivada. Actívala en la configuración.";

    public string Info_Credits => "Colaboradores y créditos";
    public string Info_Licenses => "Textos de las licencias";

    public string PluginLog_Title => "Niveles de registro de complementos";
    public string PluginLog_Inherit => "Usar ajuste general";
    public string PluginLog_Off => "Desactivado";
    public string PluginLog_Tip => "El nivel del complemento sustituye al mínimo general para sus mensajes, tanto en la vista como en el archivo de registro.";

    public string Update_X64Only => "solo x64";
    public string Update_X64WindowsRequired => "requiere Windows de 64 bits";
    public string Update_SwitchToX64 => "Cambiar a 64 bits";
    public string Update_SwitchToX64Confirm => $"¿Cambiar a {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} {{0}} (64 bits, con .NET)? La aplicación se cerrará y reiniciará.";
    public string Update_SwitchToX64ConfirmStandard => $"¿Cambiar a {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} {{0}} (64 bits)? Debe estar instalado .NET 10 Desktop Runtime (x64). La aplicación se cerrará y reiniciará.";
    public string Update_SwitchToX64ConfirmAvaloniaRuntime => $"¿Cambiar a {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} {{0}} (64 bits)? Debe estar instalado el entorno de ejecución de .NET 10 (x64). La aplicación se cerrará y reiniciará.";
    public string Update_SwitchToX64Unavailable => "No hay ningún paquete compatible de 64 bits para la variante instalada.";
    public string Update_RollbackConfirm => $"¿Restaurar la versión anterior del programa? {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} se cerrará y reiniciará. Eliminar versiones antiguas también elimina esta opción de recuperación.";
    public string Storage_Downloads => "Vaciar caché de descargas";
    public string Storage_Sessions => "Eliminar sesiones GUI antiguas";
    public string Storage_DownloadConfirm => "¿Eliminar permanentemente estas descargas NSZ en caché?\n\n{0}\n\nSe conservan los plugins instalados. Los archivos podrán descargarse de nuevo.";
    public string Storage_SessionConfirm => "¿Eliminar permanentemente estas sesiones GUI de Kronos?\n\n{0}\n\nATENCIÓN: se eliminarán todos sus archivos, resultados y ajustes. Guarde antes lo que necesite. Se conservan las instalaciones de Kronos.";
    public string Storage_DownloadEmpty => "No hay descargas que se puedan eliminar. Se conservan los archivos abiertos o protegidos.";
    public string Storage_SessionEmpty => "No hay sesiones de Kronos que se puedan eliminar. Solo se ofrecen sesiones de más de 24 horas. Cierre las consolas de Kronos, Python y cmd. Se conservan las sesiones con claves o archivos bloqueados.";
    public string Storage_Done => "Se eliminaron {0} elemento(s).";
    public string Update_Cleanup => "Eliminar versiones antiguas";
    public string Update_CleanupConfirm => "¿Eliminar permanentemente estas versiones antiguas o copias de actualización?\n\n{0}\n\nYa no se podrá volver a estas versiones. Se conservan la versión actual y los ejecutables personalizados configurados.";
    public string Update_CleanupEmpty => "No hay versiones antiguas aptas para eliminar. Se conservan las actualizaciones en curso, recientes o fallidas.";
    public string Update_CleanupDone => "Se eliminaron {0} versiones antiguas o copias de actualización.";
    public string BatchDetails_Show => "Mostrar el panel de detalles";
    public string BatchDetails_Hide => "Ocultar el panel de detalles";
    public string BatchPackages_SummaryOrder => "Usar el orden original de los paquetes en los resúmenes";
    public string BatchPackages_SummaryOrderTip => "Desactivado (predeterminado): los valores de cada columna combinada se ordenan independientemente del orden de los paquetes.\n\n- Tipo: Base / Update / DLC.\n- Versión, versión mostrada y versión mínima del sistema: la más alta primero, por ejemplo 22.0.0 / 17.0.0 / 2.0.0. Los componentes se comparan numéricamente.\n- Clave maestra: la revisión más alta primero, por ejemplo MasterKey 10 / MasterKey 9 / MasterKey 2.\n- Otros textos e identificadores: orden alfabético ascendente (A–Z), sin distinguir mayúsculas.\n\nCada columna se ordena por separado. Los valores en la misma posición de distintas columnas no pertenecen necesariamente al mismo paquete.\n\nActivado: los valores conservan el orden original de los paquetes en el archivo.\n\nTambién se aplica a las exportaciones CSV/Excel combinadas. El orden y la numeración de las filas individuales (::1, ::2, …) no cambian.";
    public string BatchPackages_Title => "Paquetes múltiples";
    public string BatchPackages_Display => "Mostrar los paquetes en filas individuales (::1, ::2, …)";
    public string BatchPackages_Export => "Exportar los paquetes en filas individuales (::1, ::2, …)";
    public string BatchPackages_Tip => "Cada fila muestra los metadatos de un paquete. La ruta, el tamaño, la verificación y las acciones se refieren al archivo contenedor completo. La visualización y la exportación son independientes.";
    public string BatchExport_Title => "Exportación por lotes";
    public string BatchExport_VisibleOnly => "Exportar solo columnas visibles en el orden de la tabla (si no: todas en el orden predeterminado)";
    public string BatchExport_Format => "Formato de exportación predeterminado";
    public string BatchExport_NoColumns => "No hay columnas visibles. Muestre al menos una antes de exportar.";
    public string BatchExport_InvalidExtension => "Elija un nombre de archivo .csv o .xlsx.";
    public string Package_PublicationRecovery => "La publicación se ha interrumpido. Los archivos validados se conservan en las siguientes carpetas. Una carpeta con NXFV-INCOMPLETE.txt está incompleta.";
    public string Features_PackageOperations => "Activar combinar / dividir / NSP ↔ XCI (experimental)";
    public string Features_PackageOperationsDisabled => "Esta función experimental está desactivada. Actívela en Ajustes → Funciones y reinicie la aplicación.";
    public string Package_Title => "Combinar / Dividir / Convertir (experimental)";
    public string Package_Engine => "Motor de paquetes";
    public string RustBackend_Title => "nscb_rust – motor";
    public string RustBackend_Tip => "NxFileViewer usa este motor para la compresión y las operaciones internas de paquetes. NSCB Desktop añade una interfaz opcional.";
    public string RustDesktop_Title => "NSCB Desktop – interfaz externa opcional";
    public string RustDesktop_Tip => "Añade una ventana independiente a nscb_rust. Requiere el motor nscb_rust; esta interfaz no es necesaria para las funciones internas de NxFileViewer.";
    public string Package_RustPath => "cxfcxf / nscb_rust — ejecutable";
    public string Package_KronosPath => "Kronos — carpeta portátil (runtime y ztools)";
    public string Package_Tip => "Aplica los ajustes antes de iniciar. Selecciona una versión por título. Se conservan los archivos originales y los resultados se guardan en una carpeta nueva. Los botones de descarga instalan y activan el motor directamente. nscb_rust se puede seleccionar por separado para la compresión.";
    public string Package_MergeNsp => "Combinar → NSP";
    public string Package_MergeXci => "Combinar → XCI";
    public string Package_ConvertNsp => "Convertir → NSP";
    public string Package_ConvertXci => "Convertir → XCI";
    public string Batch_SplitAllPackages => "Dividir todos los multipaquetes…";
    public string Batch_MergeAllPackages => "Combinar paquetes…";
    public string Batch_KeepSourceFormat => "Conservar formato de origen (NSP/XCI)";
    public string Batch_MergeByGame => "Por ID de juego (juego + actualizaciones + DLC)";
    public string Batch_MergeAcrossGames => "Paquete de varios juegos";
    public string Batch_StartPackageJob => "Iniciar";
    public string Batch_PackageSkipped => "No procesados:";
    public string Batch_MergeAutoSplitPrompt => "Se encontraron paquetes de varios juegos con contenido adicional compatible. ¿Dividirlos temporalmente y combinar por ID de juego? Se conservan los archivos originales.";
    public string Batch_MergeNeedsSplit => "Varios juegos: dividir primero";
    public string Batch_MergeUnknownGame => "ID de juego desconocido: volver a analizar";
    public string Batch_MergeSingleFile => "No hay otro paquete para este juego";
    public string Package_SplitNotRequired => "Este archivo no contiene varios contenidos para dividir. Se omitió la división.";
    public string Package_Split => "Dividir contenido → NSP";
    public string Package_SplitXci => "Dividir contenido → XCI";
    public string Package_Destination => "Seleccionar carpeta de salida";
    public string Package_Inputs => "Seleccionar archivos NSP/XCI locales";
    public string Package_Done => "Carpeta de salida: ";
    public string Package_Missing => "El motor seleccionado no está configurado o está incompleto.";
    public string Package_Invalid => "La validación de salida ha fallado. No se ha publicado ningún resultado.";
    public string Package_Ready => "Listo";
    public string Package_Apply => "Ajuste guardado: ";

    public string XciRepair_Title => "Reparar el contenedor XCI";
    public string XciRepair_Inspect => "Buscando errores conocidos de estructura XCI…";
    public string XciRepair_Prompt => "Se ha detectado un error conocido y reparable en «{0}»: {1}\n\n¿Crear y abrir una copia reparada? El original no cambiará. La copia se verificará por completo antes de guardarla.";
    public string XciRepair_HeaderIssue => "La cabecera Gamecard no coincide con el contenido.";
    public string XciRepair_LayoutIssue => "Los tamaños de las entradas tras descomprimir son incorrectos. El XCZ correspondiente en la misma carpeta permite corregirlos.";
    public string XciRepair_SaveCopy => "Guardar la copia XCI reparada";
    public string XciRepair_Copying => "Copiando XCI para reparar…";
    public string XciRepair_Verifying => "Verificando el XCI reparado";
    public string XciRepair_NewFileRequired => "Elija un nombre nuevo terminado en .xci. No se sobrescribirán archivos existentes.";
    public string XciRepair_SourceChanged => "El archivo o su fuente XCZ ha cambiado desde la comprobación. Ábralo de nuevo.";
    public string XciRepair_VerificationFailed => "La copia reparada no ha superado la verificación de integridad.";
    public string XciRepair_Failed => "La reparación no se ha completado. El original permanece intacto.\n\n{0}";
    public string Features_Nand => "Activar las funciones NAND";
    public string Features_NandDisabled => "Las funciones NAND están desactivadas. Actívelas en los ajustes y reinicie.";
    public string Features_DirectStarts => "Inicio directo de interfaces externas";
    public string Features_NszGui => "Inicio directo de NSZ";
    public string Features_NandGui => "Inicio directo de NxNandManager";
    public string Features_RustDesktopGui => "Abrir la interfaz externa opcional NSCB Desktop";
    public string Features_KronosGui => "Inicio directo de Kronos / NSC_BUILDER";
    public string Plugin_General => "General";
    public string Plugin_Compression => "Comprimir / Descomprimir";
    public string Plugin_Install => "Instalar plugin";
    public string Output_Title => "Carpeta de salida";
    public string Output_NextToSource => "Junto al origen";
    public string Output_ActionSubdirectory => "Subcarpeta por acción";
    public string Output_Custom => "Carpeta personalizada";
    public string Output_Browse => "Examinar …";
    public string Output_Merge => "Fusionar";
    public string Output_Split => "Dividir";
    public string Output_Compression => "Compresión";
    public string Output_Decompression => "Descompresión";
    public string Output_OpenBatch => "Abrir en Batch";
    public string Output_Defaults => "Carpetas de salida predeterminadas";
    public string Output_Engine => "Motor";
    public string Batch_GameSorting => "Mostrar multipaquetes por separado (:1, :2 …)";
    public string Batch_GameSortAlphabetical => "Ordenar por título del juego base";
    public string Features_NszPlugin => "Activar compresión / descompresión";
    public string Features_NandPlugin => "Activar el plugin NxNandManager";
    public string Features_Firmware => "Activar la verificación del firmware";
    public string Features_FirmwareDisabled => "La verificación del firmware está desactivada. Actívela en los ajustes y reinicie.";
    public string Features_Title => "Funciones opcionales";
    public string Features_Plugins => "Activar plugins (NSZ / NxNandManager)";
    public string Features_Mtp => "Activar MTP (experimental)";
    public string Features_Restart => "Los cambios se aplican después de reiniciar la aplicación.";
    public string Features_PluginsDisabled => "Los plugins están desactivados. Actívelos en los ajustes y reinicie.";

    public string Nand_Detected => "Firmas NAND detectadas. Integridad sin comprobar.";
    public string Nand_OpenSave => "Abrir partida guardada";
    public string Nand_LeaveSave => "Volver a la partición";
    public string Nand_ExportSave => "Exportar partida completa…";
    public string Nand_ExplorerTitle => "Título";
    public string Nand_ExplorerUserId => "ID de usuario";
    public string Nand_NameCandidate => "Candidato NAND identificado por el nombre. Consulte la información NAND para confirmar y obtener detalles.";
    public string Nand_Installed => "Plugin NxNandManager instalado";
    public string Nand_CustomUpdate => "Borre y aplique la ruta EXE personalizada para usar descargas gestionadas.";
    public string Nand_Updating => "Descargando y comprobando NxNandManager…";
    public string Nand_Open => "Abrir volcado NAND…";
    public string Nand_Info => "Información NAND";
    public string Nand_Export => "Exportar partición…";
    public string Nand_SettingsTip => "La ruta instalada se completa automáticamente. Gestione las versiones en Actualizaciones. Otro ejecutable seleccionado manualmente no se sobrescribe.";
    public string Nand_BisKeys => $"Archivo de claves BIS (opcional; vacío = prod.keys activo de {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)})";
    public string Nand_Tip => "Abra un volcado NAND (primer archivo si está dividido). La exportación copia la partición tal como está, sin descifrar. Configure NxNandManager en Ajustes → Plugins.";
    public string Nand_NewTarget => "Seleccione un archivo local nuevo. No se pueden reemplazar archivos existentes.";
    public string Nand_SourceMissing => "El archivo NAND de origen falta o no es local.";
    public string Nand_NotInstalled => "NxNandManager no está instalado. Instálelo en Ajustes → Updates → Plugins.";
    public string Nand_OpenDrive => "Abrir unidad…";
    public string Nand_Explorer => "Explorador NAND";
    public string Nand_ExplorerUp => "Carpeta superior";
    public string Nand_ExportFile => "Exportar archivo…";
    public string Nand_ExplorerFolder => "Carpeta";
    public string Nand_DriveTip => "Seleccione una unidad NAND. Acceso de solo lectura. Los discos físicos pueden requerir permisos de administrador.";
    public string Nand_KeysMissing => "El archivo de claves BIS configurado no existe.";
    public string Nand_ExportFailed => "NxNandManager no generó un archivo de partición con contenido.";
    public string Nand_ExportDone => "Partición exportada.";
    public string Nand_Cancelled => "Cancelado o tiempo de consulta de información agotado.";
    public string DataUpdate_Firmware => "Hashes de firmware";
    public string DataUpdate_Title => "Actualizaciones";
    public string DataUpdate_Titles => "Actualizar TitleDB";
    public string BatchNaming_Unchecked => "Sin comprobar";
    public string DataUpdate_LocalFirmwareVersion => "Referencias locales hasta el firmware {0}.";
    public string DataUpdate_NoLocalFirmware => "No hay referencias locales de firmware instaladas.";
    public string DataUpdate_TitleCatalogDate => "TitleDB {0}: caché local actualizada el {1}.";
    public string DataUpdate_TitleCatalogMissing => "TitleDB {0}: sin catálogo local.";
    public string DataUpdate_OnlineFirmwareVersion => "Referencias en línea hasta el firmware {0}.";
    public string Keys_ExistingValidation => "Archivo existente:";
    public string Keys_IncomingValidation => "Archivo nuevo:";
    public string Keys_ReplaceDownloaded => "¿Usar las claves descargadas y reemplazar el archivo existente?";
    public string Keys_SaveTicketKeys => "Guardar claves de ticket faltantes en title.keys";
    public string Keys_ImportTitleKeys => "Importar claves de título faltantes";
    public string Keys_ImportTitleKeysNoTarget => "No se encontró un archivo title.keys activo. Seleccione un archivo de destino y guarde la configuración.";
    public string Keys_ImportTitleKeysResult => "Añadidas: {0} · Líneas no válidas omitidas: {1}";
    public string Keys_TicketConflict => "Conflicto de clave de ticket para {0} en {1}: entrada existente conservada.";
    public string Keys_TicketSaved => "Clave de ticket para {0} guardada en {1}.";
    public string Tinfoil_StabilityHint => "Tinfoil puede estar temporalmente no disponible o ser inestable. Si falla, inténtelo más tarde o seleccione otra fuente.";
    public string DataUpdate_TitleTip => "Actualiza GitHub TitleDB para la región guardada y US en la carpeta del programa. El proveedor seleccionado no cambia.";
    public string DataUpdate_FirmwareTip => "Las comprobaciones descargan referencias sin caché permanente. Solo el botón separado guarda el paquete sin conexión y conserva las referencias anteriores.";
    public string DataUpdate_CheckFirmware => "Comprobar hashes en línea";
    public string DataUpdate_SaveFirmware => "Actualizar hashes sin conexión";
    public string DataUpdate_Working => "Actualizando…";
    public string DataUpdate_TitlesDone => "TitleDB {0} actualizada: {1} entradas con US.";
    public string DataUpdate_FirmwareSaved => "Hashes sin conexión actualizados: {0} archivos.";
    public string DataUpdate_FirmwareChecked => "Hashes en línea comprobados: {0} archivos, sin guardar.";
    public string Update_Title => "Actualizaciones del programa";
    public string Update_IncludePrereleases => "Incluir versiones preliminares en las actualizaciones del programa";
    public string Update_Prerelease => "Versión preliminar";
    public string Update_Auto => "Buscar actualizaciones al iniciar";
    public string Update_Check => "Buscar actualizaciones";
    public string Update_Install => "Descargar e instalar";
    public string Update_RateLimited => "Límite de consultas de GitHub alcanzado. Reintente después de {0:g}.";
    public string Update_CachedAt => "Resultado guardado del {0:g}.";
    public string Update_Checking => "Buscando actualizaciones…";
    public string Update_Current => "No hay una versión publicada más reciente.";
    public string Component_UpdateAvailable => "Actualización disponible.";
    public string Component_NotInstalled => "No instalado.";
    public string Component_CustomVersion => "Versión personalizada: comprobación automática no disponible.";
    public string Update_Available => "La versión {0} está disponible.";
    public string Update_Failed => "La actualización falló.";
    public string Update_Confirm => $"¿Descargar e instalar la versión {{0}}? {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} se reiniciará. Se conservan claves, ajustes y plugins.";
    public string Update_Downloading => "Descargando y verificando…";
    public string Update_Installing => "Instalando…";
    public string Update_Cancelled => "Actualización cancelada.";
    public string Nsz_Engine => "Motor de compresión / descompresión";
    public string Nsz_Mode => "Modo de compresión";
    public string Nsz_ModeAuto => "Automático (NSZ: solid, XCZ: bloques)";
    public string Nsz_ModeSolid => "Solid / sin bloques";
    public string Nsz_ModeBlock => "Compresión por bloques";
    public string Nsz_BlockSize => "Tamaño de bloque";
    public string Nsz_ModeTip => "Solid comprime un poco mejor. Los bloques permiten lecturas rápidas hacia atrás y aleatorias. Estas opciones solo se aplican al comprimir.";
    public string Workspace_Plugins => "Complementos";
    public string Workspace_Home => "Inicio";
    public string Workspace_File => "Verificación de archivo";
    public string Workspace_Menu => "Menú principal";
    public string Nsz_Replace => "Reemplazar";
    public string Nsz_Number => "Guardar con numeración";
    public string TitlePage_Custom => "Personalizada";
    public string Info_WithRuntime => "Con .NET integrado";
    public string Info_WithoutRuntime => "Sin .NET integrado — requiere .NET 10 Desktop Runtime";
    public string Info_Description => $"{(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} muestra y verifica archivos de Nintendo Switch: NSP, NSZ, XCI, XCZ, NCA, ZIP y 7z, firmware y conversión NSZ.";
    public string Info_Shortcuts => "Atajos de teclado";
    public string Info_Interface => "Interfaz";
    public string Info_ProgramDelivery => "Paquete de la aplicación";
    public string Info_Report => "Informar de un error o solicitar una función";
    public string Info_ReportIssue => "Informar de un problema";
    public string Info_Polls => "Encuestas";
    public string Info_ViewPolls => "Ver encuestas";
    public string Info_OnePoll => "Una encuesta abierta";
    public string Info_OpenPolls => "{0} encuestas abiertas";
    public string Info_SupportId => "ID de soporte";
    public string Info_RefreshSupportId => "Actualizar ID de soporte";
    public string Info_CopySupportId => "Copiar";
    public string Info_SearchReports => "Buscar mis informes";
    public string Info_SupportPublic => "Visible públicamente en tus informes.";
    public string Info_SupportUnavailable => "No se ha configurado un servicio de informes válido para el ID de soporte.";
    public string Info_SupportChecking => "Comprobando el ID de soporte…";
    public string Info_SupportFailed => "No se pudo verificar el ID de soporte. El ID mostrado procede de la última consulta correcta.";
    public string Info_License => "Licencia del programa";
    public string Info_ThirdParty => "Avisos de componentes de terceros";
    public string Info_Coffee => "Invítame a un café";
    public string Info_SupportMe => "Apóyame";
    public string SystemReport_Disable => "Desactivar";
    public string SystemReport_Enable => "Activar";
    public string SystemReport_ClosingHint => "Elige Activar o Desactivar. La aplicación espera tu respuesta y guarda la elección. Puedes cambiarla en Ajustes.";
    public string SystemReport_Explanation => "El informe del sistema muestra qué sistemas operativos y versiones (por ejemplo, Windows 10 o Windows 11), arquitecturas, entornos de .NET y versiones de la aplicación se usan.\n\nMe alegra que actives el informe del sistema si quieres participar. Tu informe me ayuda a orientar las pruebas y el desarrollo hacia los sistemas que usáis a diario. ¡Gracias por tu apoyo!\n\nLa aplicación no mide el tiempo de uso. Los gráficos públicos muestran cifras agregadas.\n\nEl informe incluye un identificador derivado localmente del identificador de instalación de Windows, las versiones de la aplicación y de la compilación, el sistema operativo y la plataforma, las arquitecturas del proceso y del sistema, WPF/Avalonia, el modo de distribución de .NET, su versión y su identificador de ejecución.\n\nEl servicio guarda el último informe y registros diarios para ver la evolución. El identificador persistente puede vincularse internamente a tus solicitudes de soporte, por lo que los datos son seudónimos. El identificador original de Windows, tu nombre visible, los nombres de archivo, las rutas personales, el contenido de los archivos y los registros de sesión quedan fuera del informe.\n\nEl envío se realiza por HTTPS al iniciar la aplicación cada 7 días si los informes del sistema están activados. Si el servicio no está disponible, la aplicación se inicia con normalidad. Puedes modificar esta opción en Ajustes → Programa.";
    public string SystemReport_Heading => "¿Enviar el informe del sistema?";
    public string SystemReport_Title => "Informe del sistema";
    public string Feedback_AccountName => "Usuario de GitHub: {0}";
    public string Polls_Refresh => "Actualizar";
    public string Polls_ServiceUnavailable => "No se ha configurado el servicio de encuestas.";
    public string Polls_Loading => "Cargando encuestas…";
    public string Polls_None => "Actualmente no hay encuestas.";
    public string Polls_DeclineHint => "No participar oculta el recordatorio. Puedes cambiar de opinión más tarde.";
    public string Polls_LoadFailed => "No se pudieron cargar las encuestas. Actualiza la lista antes de reintentar para comprobar si se guardó tu respuesta.";
    public string Polls_Declined => "No estás participando.";
    public string Polls_Saved => "Se guardó tu respuesta.";
    public string Polls_Closed => "Cerrada";
    public string Polls_Open => "Abierta";
    public string Polls_FreeTextHint => "Solo el responsable puede ver el texto libre (máximo 2000 caracteres).";
    public string Polls_Responses => "respuestas";
    public string Polls_SendResponse => "Enviar respuesta";
    public string Polls_ResponseRequired => "Escribe una respuesta.";
    public string Polls_Removed => " (Eliminada)";
    public string Polls_Votes => "votos";
    public string Polls_YourVote => " · Tu voto";
    public string Polls_Vote => "Votar";
    public string Polls_ChoiceRequired => "Selecciona una respuesta.";
    public string Polls_Rejoin => "Participar de todos modos";
    public string Polls_Decline => "No participar";
    public string Feedback_Title => "Informar de un error o solicitar una función";
    public string Feedback_Notice => "Usa este formulario para informar de errores o solicitar funciones. El informe será público en GitHub. Quita los datos personales del texto.";
    public string Feedback_SignInNotice => "GitHub: inicia sesión primero. Este paso no envía el informe.";
    public string Feedback_DisplayName => "Nombre visible sin GitHub (opcional)";
    public string Feedback_DisplayNameHint => "Se muestra públicamente en el ticket. Se admiten letras, números, espacios, puntos, _ y -.";
    public string Feedback_Subject => "Título";
    public string Feedback_Description => "Descripción (error o solicitud de función)";
    public string Feedback_SignIn => "Iniciar sesión con GitHub";
    public string Feedback_SendSignedIn => "Enviar a GitHub (con sesión iniciada)";
    public string Feedback_AccountDescription => "Enviar con tu cuenta de GitHub";
    public string Feedback_SendAnonymous => "Enviar a GitHub (sin iniciar sesión)";
    public string Feedback_IncludeLog => "Compartir un extracto anonimizado del registro en el ticket público de GitHub";
    public string Feedback_PrivateLog => "Enviar el registro de sesión original en privado al responsable";
    public string Feedback_PrivateLogHint => "Archivo sin modificar, hasta 5 MiB. Puede contener nombres y rutas personales. Para descargarlo se requiere una sesión de administrador. Las dos opciones son independientes.";
    public string Feedback_LogPreview => "Extracto anonimizado del registro (revísalo antes de enviarlo, puedes editarlo)";
    public string Feedback_InvalidServiceUrl => "La URL del servicio de informes no es válida.";
    public string Feedback_ServiceRequired => "Configura el servicio de informes para enviar informes desde la aplicación.";
    public string Feedback_IdLoadFailed => "No se pudo cargar el ID: ";
    public string Feedback_ConfirmInBrowser => "GitHub: confirma el inicio de sesión en el navegador…";
    public string Feedback_AccountNameUnavailable => "Cuenta de GitHub conectada (nombre no disponible)";
    public string Feedback_UpdateAccountService => "Se confirmó el inicio de sesión. Actualiza el servicio de informes para mostrar el nombre de la cuenta.";
    public string Feedback_SignInSucceeded => "GitHub: sesión iniciada. Ya puedes enviar el informe.";
    public string Feedback_SignInUnsupported => "GitHub: el servicio de informes aún no admite este inicio de sesión.";
    public string Feedback_DeployService => "Instala la versión actual de tools/feedback/public/report.php en el servidor. No se envió ningún informe.";
    public string Feedback_SignInRateLimited => "GitHub: demasiados intentos de inicio de sesión. Inténtalo más tarde.";
    public string Feedback_NotSent => "No se envió ningún informe.";
    public string Feedback_SignInFailed => "GitHub: el inicio de sesión falló o caducó. Vuelve a iniciar sesión.";
    public string Feedback_CheckSignIn => "No se envió ningún informe. Comprueba la conexión y confirma el inicio de sesión en el navegador.";
    public string Feedback_ReadSessionLogFailed => "No se pudo leer el registro de la sesión actual.";
    public string Feedback_SignInFirst => "GitHub: inicia sesión primero.";
    public string Feedback_FieldsRequired => "Completa ambos campos.";
    public string Feedback_InvalidDisplayName => "Usa solo los caracteres indicados para el nombre visible.";
    public string Feedback_SystemIdUnavailable => "No se pudo determinar la identidad del sistema.";
    public string Feedback_LogExcerpt => "Registro de sesión (extracto)";
    public string Feedback_ReportTooLong => "El informe es demasiado largo. Acorta la descripción o el extracto del registro.";
    public string Feedback_Preparing => "Preparando el informe…";
    public string Feedback_OriginalLogTooLarge => "El registro de sesión original supera el límite de 5 MiB.";
    public string Feedback_OriginalLogUnreadable => "No se pudo leer el registro de sesión original. No se envió el informe.";
    public string Feedback_ReportWithLogTooLarge => "El informe con el registro original es demasiado grande.";
    public string Feedback_Sending => "Enviando el informe…";
    public string Feedback_PrivateLogUnsupported => "El servicio no confirmó el almacenamiento del registro privado. Actualiza el servicio web.";
    public string Feedback_PrivateLogUnconfirmed => " No se confirmó el almacenamiento del registro privado. Actualiza el servicio web.";
    public string Feedback_SignInExpired => "GitHub: la sesión caducó. Vuelve a iniciar sesión.";
    public string Feedback_NotAccepted => "No se aceptó el informe.";
    public string Feedback_ReportRateLimited => "Demasiados informes. Inténtalo más tarde.";
    public string Feedback_SavedConfirmationIncomplete => "Informe guardado para el responsable (recibo {0}). No se pudo completar la confirmación en GitHub.";
    public string Feedback_ConfirmationPending => "GitHub: confirmación pendiente.";
    public string Feedback_CreationUnconfirmed => "No se pudo confirmar la creación del ticket. Revisa los tickets de GitHub antes de volver a intentarlo.";
    public string Feedback_SavedDeliveryPending => "Informe guardado para el responsable (recibo {0}). El envío a GitHub está pendiente.";
    public string Feedback_AuthorizationIncomplete => " No se pudo completar la autorización de GitHub. El responsable aún puede leer el informe.";
    public string Feedback_DeliveryReview => " El responsable revisará el envío.";
    public string Feedback_IssueCreated => "Se creó el ticket.";
    public string DataMigrationTitle => "Migrar los datos de la aplicación";
    public string DataLocation_Title => "Carpeta de datos";
    public string DataLocation_Choose => "¿Qué carpeta de datos existente quieres usar?";
    public string DataLocation_DeleteOthers => "Eliminar permanentemente las carpetas de datos no seleccionadas";
    public string DataLocation_DeleteDetails => "Se eliminarán los ajustes, las claves y todos los demás archivos de estas carpetas:";
    public string DataLocation_DeleteFailed => "No se pudieron eliminar por completo todas las carpetas no seleccionadas.";
    public string DataLocation_Portable => "Junto al programa";
    public string DataLocation_Documents => "Documentos";
    public string DataLocation_Local => "Datos locales del usuario";
    public string DataLocation_Active => "activa";
    public string DataLocation_Destination => "Carpeta de destino";
    public string DataLocation_ExistingAtStartup => "Puedes seleccionar esta carpeta existente la próxima vez que inicies la aplicación.";
    public string DataLocation_Move => "Mover la carpeta de datos…";
    public string DataLocation_RestartMove => "¿Reiniciar NxFileViewer y mover los datos a esta carpeta?";
    public string DataLocation_RestartMerge => "¿Reiniciar NxFileViewer para migrar los datos? Los archivos transferidos correctamente se eliminarán de su ubicación anterior. Se conservarán los archivos que sean distintos.";
    public string DataLocation_StartupOffer => "¿Migrar los datos antiguos de la aplicación? Tras verificar las copias, se eliminarán los originales. Los archivos que sean distintos se conservarán en su ubicación anterior.";
    public string DataLocation_Preparing => "Preparando la migración…";
    public string DataLocation_Copying => "Copiando los datos de la aplicación…";
    public string DataLocation_Cleaning => "Verificando las copias y eliminando los originales…";
    public string DataLocation_Moving => "Moviendo la carpeta de datos…";
    public string DataLocation_Moved => "Carpeta de datos movida a {0}.";
    public string DataLocation_Complete => "Migración completada. Archivos copiados: {0}, originales eliminados: {1}, archivos distintos conservados: {2}.";
    public string DataLocation_Error => "No se pudo abrir la carpeta de datos.";
    public string DataLocation_Retry => "Reintentar";
    public string DataLocation_CancelMove => "Cancelar el traslado";
    public string PluginLayout_Title => "Actualizar la estructura de complementos";
    public string PluginLayout_Offer => "¿Mover los complementos administrados a carpetas activas fijas y archivar las versiones anteriores en archivos ZIP?";
    public string PluginLayout_Progress => "Actualizando las carpetas de los complementos y creando copias ZIP…";
    public string DataMigrationConfirm => "¿Copiar los datos a la nueva carpeta? Se conservarán los archivos existentes.";
    public string DataMigrationComplete => "Archivos copiados: {0}. Ya existentes: {1}. Reinicia NxFileViewer.";
    public string LinuxShortcuts => "Accesos directos";
    public string LinuxShortcutMenu => "Crear en el menú de aplicaciones";
    public string LinuxShortcutDesktop => "Crear en el escritorio";
    public string LinuxShortcutNoDesktop => "No se ha configurado la carpeta del escritorio.";
    public string LinuxShortcutCreated => "Acceso directo creado";
    public string LinuxShortcutAllow => "Según tu escritorio, selecciona «Permitir iniciar» una vez.";
    public string LinuxShortcutNoExecutable => "No se pudo encontrar la ruta del programa.";
    public string BatchHistory_Show => "Mostrar";
    public string BatchHistory_LoadedNotice => "Cargado del historial.\nEl logotipo no se guardó.";
    public string BatchHistory_Title => "Últimas comprobaciones";
    public string BatchHistory_SaveLogos => "Guardar logotipos en el historial";
    public string BatchHistory_Enable => "Guardar el historial de comprobaciones";
    public string BatchHistory_Limit => "Número de comprobaciones guardadas (1–100)";
    public string BatchHistory_Resume => "Continuar";
    public string Dialog_Yes => "Sí";
    public string Dialog_No => "No";
    public string Nsz_Cancel => "Cancelar";
    public string Nsz_DeleteSourcePrompt => "¿Eliminar los archivos de origen tras convertir y verificar correctamente? Se conservan si falla.";
    public string Nsz_SourceDeleted => "Origen eliminado";
    public string Nsz_SourceDeleteFailed => "No se pudo eliminar el origen";
    public string Nsz_Compress => "Comprimir y verificar…";
    public string Nsz_Decompress => "Descomprimir y verificar…";
    public string Nsz_CompressValid => "Comprimir archivos válidos…";
    public string Nsz_DecompressValid => "Descomprimir archivos válidos…";
    public string Nsz_Update => "Instalar / actualizar plugin…";
    public string Nsz_Rollback => "Usar versión anterior";
    public string Nsz_SelectDestination => "Seleccionar carpeta de destino";
    public string Nsz_PythonRuntimeFailed => "NSZ no pudo cargar su DLL Python integrada. Falló antes de comprobar claves o archivos. Selecciona otra CLI NSZ funcional en Ajustes → Plugin nicoboss/nsz.";
    public string Nsz_NotInstalled => "Plugin nicoboss/nsz no está instalado.";
    public string Nsz_Updating => "Actualizando el plugin NSZ…";
    public string Nsz_SourceSize => "Tamaño original (bytes)";
    public string Nsz_OutputSize => "Tamaño final (bytes)";
    public string Nsz_Verified => "Resultado verificado";
    public string Nsz_Summary => "{0} convertidos y verificados; {1} fallidos; {2} sin procesar. Se conservaron los originales.";
    public string Nsz_SettingsTip => "Motor y rutas para comprimir / descomprimir. Las rutas instaladas se completan automáticamente. Se verifican origen y resultado; gestione versiones en Actualizaciones.";
    public string Nsz_CheckUpdates => "Buscar actualizaciones estables antes de convertir";
    public string Nsz_Level => "Nivel de compresión (1–22)";
    public string Nsz_OutputExists => "El archivo de destino ya existe:";
    public string Nsz_SourceInvalid => "Falló la verificación del original:";
    public string Nsz_OutputInvalid => "Falló la verificación del resultado:";
    public string Nsz_OutputMissing => "NSZ no creó el archivo esperado.";
    public string Nsz_KeysMissing => "No se ha cargado prod.keys.";
    public string Nsz_Incompatible => "Esta CLI NSZ no admite las opciones necesarias.";
    public string Nsz_OfflineFallback => "Actualización no disponible; se usa la versión NSZ instalada.";
    public string Firmware_NoReferences => "Hashes no disponibles: GitHub inaccesible y referencias locales ausentes o inválidas.";
    public string Firmware_LoadingOnline => "Cargando hashes de firmware desde GitHub…";
    public string Firmware_OnlineSource => "Fuente: GitHub (cargada para esta comprobación).";
    public string Firmware_OfflineSource => "GitHub no disponible. Se usan hashes incluidos; pueden faltar versiones recientes.";
    public string Firmware_BrowseZip => "Seleccionar ZIP / 7z…";
    public string Firmware_NcaMatches => "Esta NCA se incluye en estas versiones:";
    public string Firmware_Versions => "Version(es) del firmware";
    public string Firmware_Title => "Verificación de firmware";
    public string Firmware_Unknown => "No se encontró una referencia de firmware.";
    public string Firmware_Summary => "{0}/{1} archivos válidos; faltantes: {2}, modificados: {3}, adicionales: {4}, duplicados: {5}.";
    public string Firmware_Missing => "Faltante";
    public string Firmware_Changed => "Modificado (tamaño/SHA-256)";
    public string Firmware_Renamed => "Nombre incorrecto (contenido coincidente)";
    public string Firmware_RenamedSummary => "Nombres incorrectos: {0}.";
    public string Firmware_Extra => "NCA adicional";
    public string Firmware_Duplicate => "Nombre duplicado";

    public override bool IsFallback => true;
    public override string DisplayName => "Español";
    public override string CultureName => "es-ES";
    public override string LanguageAuto => "Auto";

    public string FileNotSupported_Log => "El Archivo «{0}» no es soportado.";
    public string OpenSdCard => "Abrir tarjeta SD";
    public string OpenSdContents => "Abrir contenido de la tarjeta SD";
    public string OpenSdContentsTip => "Selecciona la tarjeta SD o una carpeta Contents. Usa el selector sobre la vista general para cambiar entre los contenidos de Nintendo y emuMMC detectados. El contenido cifrado requiere las claves SD correspondientes.";
    public string OpenFile_Filter => "Nintendo Switch files (*.nsp;*.nsz;*.xci;*.xcz;*.nca;*.nro;*.zip;*.7z;*.bin;*.img;*.00)|*.nsp;*.nsz;*.xci;*.xcz;*.nca;*.nro;*.zip;*.7z;*.bin;*.img;*.00|Paquetes de juegos Switch (*.nsp;*.nsz;*.xci;*.xcz)|*.nsp;*.nsz;*.xci;*.xcz|Archivos comprimidos (*.zip;*.7z)|*.zip;*.7z|Archivos de contenido Switch (*.nca)|*.nca|Imágenes NAND y volcados divididos (*.bin;*.img;*.00)|*.bin;*.img;*.00|All files (*.*)|*.*";
    public string MenuItem_File => "Archivo";
    public string MenuItem_Open => "Abrir...";
    public string MenuItem_OpenLast => "Abrir _reciente";
    public string MenuItem_Close => "Cerrar";
    public string MenuItem_Exit => "Salir";
    public string MenuItem_Tools => "Herramientas";
    public string MenuItem_CheckIntegrity => "Verificar _integridad";
    public string MenuItem_CheckDirectoryIntegrity => "Verificar integridad de carpeta…";
    public string BatchNaming_Title => "Nombres";
    public string BatchNaming_Matches => "Coincide";
    public string BatchNaming_Differs => "No coincide";
    public string BatchNaming_Check => "Comprobar nombres";
    public string BatchNaming_RenameAll => "Renombrar los que no coinciden";
    public string BatchNaming_Error => "Error de nombre";
    public string BatchIntegrity_Title => "Verificación de archivos por lotes";
    public string BatchIntegrity_SelectDirectory => "Seleccionar carpeta con archivos de Switch";
    public string BatchIntegrity_Browse => "Examinar…";
    public string BatchIntegrity_IncludeSubdirectories => "Incluir subcarpetas";
    public string BatchTable_Games => "Juegos";
    public string BatchTable_Type => "Tipo";
    public string BatchTable_ConfirmResetFiltersAndSort => "¿Restablecer la búsqueda, todos los filtros y la ordenación de la tabla por lotes?";
    public string BatchTable_ConfirmResetColumns => "¿Restablecer la visibilidad, el orden y el ancho predeterminados de todas las columnas? Se reemplazará la disposición guardada.";
    public string BatchTable_OpenFileManager => "Abrir en el gestor de archivos";
    public string BatchTable_ResetColumns => "Restablecer columnas";
    public string BatchTable_ConversionStatus => "Estado de conversión";
    public string BatchTable_OutputPath => "Ruta de salida";
    public string BatchTable_Columns => "Columnas…";
    public string BatchTable_Search => "Buscar";
    public string BatchTable_All => "Todos";
    public string BatchTable_ResetFiltersAndSort => "Restablecer filtros y ordenación";
    public string BatchTable_ResetFilters => "Restablecer filtros";
    public string BatchTable_ResetSort => "Restablecer orden";
    public string BatchIntegrity_File => "Archivo";
    public string BatchIntegrity_Path => "Ruta";
    public string BatchIntegrity_Error => "Error";
    public string BatchIntegrity_NszDataCorrupted => "El flujo de datos NSZ/NCZ comprimido está dañado o incompleto (falló la descompresión Zstandard).";
    public string BatchIntegrity_IntegrityFailed => "No se pudo completar la comprobación de integridad. Consulte el registro para obtener más detalles.";
    public string PackageStructure_Filesystem => "Sistema de archivos";
    public string Signature_Title => "Firma NCA";
    public string Signature_Passed => "Correcta";
    public string Signature_NotPassed => "Incorrecta";
    public string Signature_Unchecked => "Sin verificar";
    public string ToolTip_PackageStructure => "Estructura según Nx Game Info:\nScene (XCI): particiones Update, Normal y Secure.\nConvertido (XCI): solo Secure; típico de NSP → XCI.\nScene (NSP): legalinfo.xml, nacp.xml, programinfo.xml y cardspec.xml; típico de releases BBB.\nHomebrew (NSP): authoringtoolinfo.xml presente.\nCDN (NSP): certificado (.cert) y ticket (.tik); típico de volcados eShop CDN.\nConvertido (NSP): contenido NCA/NCZ y otros archivos, sin ticket/certificado ni marcadores Scene/Homebrew. Esta clasificación estructural no demuestra el origen del paquete.\nSistema de archivos: títulos NAX0 instalados en una tarjeta SD Switch.\nSolo contenido NCA: el paquete contiene únicamente archivos .nca/.ncz, sin ticket, certificado ni archivos XML adicionales. Puede ocurrir tras un reempaquetado o conversión y no demuestra que falten datos del juego.\nIncompleto: ningún contenido NCA/NCZ, ticket sin certificado (o viceversa), o particiones XCI fuera de las reglas Scene/Convertido. Describe la estructura del contenedor; la verificación de integridad comprueba los contenidos ausentes o modificados.\nNSZ/XCZ siguen las reglas de su paquete; NCZ cuenta como NCA.";
    public string ToolTip_NcaSignature => "Correcta: firmas NCA válidas, esperadas en títulos oficiales.\nIncorrecta: al menos una firma NCA inválida; posible en homebrew, inesperada en títulos oficiales.\nSin verificar: verificación NCA incompleta. Ejecute la comprobación de integridad.\nEsta indicación corresponde a las cabeceras NCA; ACID es una firma NPDM distinta.";
    public string ToolTip_Permission => "Seguro: sin acceso a servicios de archivos o bit 0x8000000000000000 desactivado.\nInseguro: acceso a servicios de archivos y bit 0x8000000000000000 activado (EraseMmc).\nPeligroso: acceso a servicios de archivos y máscara 0xffffffffffffffff (todos los permisos).\nInseguro/Peligroso solo debería aparecer en homebrew. Disponible solo para juegos base y actualizaciones. Esta clasificación no es una evaluación completa de seguridad.";
    public string ToolTip_AcidSignature => "La firma ACID es un sello digital de la sección de permisos de main.npdm. Describe los servicios del sistema y las funciones del sistema de archivos a los que puede acceder el programa.\n\nSignificado del estado mostrado:\n- Valid: la firma coincide con los datos ACID comprobados y la clave de verificación utilizada.\n- Invalid: la verificación ha fallado. Los datos pueden haberse modificado o no coincidir con la firma. Esto por sí solo no demuestra que haya software malicioso.\n- Unchecked: no se ha comprobado la firma. Su validez sigue sin determinarse.\n- Campo vacío: no hay información ACID disponible para esta vista.\n\nDiferencias entre las comprobaciones:\n- Firma ACID: comprueba la sección firmada de permisos del programa.\n- Firma NCA: comprueba la cabecera NCA.\n- Integrity: comprueba el contenido de los archivos mediante sus hashes.\n\nUna firma ACID válida no garantiza que todos los archivos estén sin modificar ni que el programa sea inofensivo.";
    public string PackageStructure_Title => "Estructura del paquete";
    public string PackageStructure_Scene => "Lanzamiento Scene";
    public string PackageStructure_Cdn => "Copia CDN";
    public string PackageStructure_Converted => "Convertido";
    public string PackageStructure_Homebrew => "Homebrew";
    public string PackageStructure_NcaOnly => "Solo contenido NCA";
    public string PackageStructure_Incomplete => "Incompleto";
    public string PackageStructure_Unknown => "Desconocido";
    public string FileInfo_FileSize => "Tamaño del archivo";
    public string FileInfo_CompressionRatio => "Relación de compresión";
    public string FileInfo_Uncompressed => "sin comprimir";
    public string FileInfo_SystemUpdate => "Actualización del sistema incluida (XCI)";
    public string BatchIntegrity_Export => "Exportar…";
    public string BatchIntegrity_Start => "Iniciar verificación";
    public string BatchIntegrity_OpenSelected => "Abrir en comprobación de archivo";
    public string BatchIntegrity_MoveSelected => "Mover…";
    public string BatchIntegrity_DeleteSelected => "Eliminar del disco…";
    public string BatchIntegrity_DeleteButton => "Eliminar";
    public string BatchIntegrity_DeleteConfirm => "¿Eliminar permanentemente {0:N0} archivo(s) del disco?";
    public string BatchIntegrity_DeleteResult => "Eliminados: {0:N0} · Fallidos: {1:N0}";
    public string BatchIntegrity_MoveValid => "Mover archivos válidos…";
    public string BatchIntegrity_SelectMoveDestination => "Seleccionar destino para archivos válidos";
    public string BatchIntegrity_Moving => "Moviendo";
    public string BatchIntegrity_Moved => "Movido";
    public string BatchIntegrity_MoveResult => "{0:N0}/{1:N0} archivos movidos · {2:N0} errores";
    public string BatchIntegrity_MoveCancelled => "Movimiento cancelado";
    public string MenuItem_Options => "Opciones";
    public string MenuItem_Settings => "Configuraciones";
    public string MenuItem_ReloadKeys => "Recargar llaves";
    public string MenuItem_OpenTitleWebPage => "Abrir sitio web del título...";
    public string MenuItem_ShowRenameToolWindow => "Herramienta de renombrado...";

    public string Packages_Title => "Archivo Multipaquete";
    public string DisplayVersion => "Versión mostrada";
    public string Presentation_Title => "Representación";
    public string ToolTip_AvailableLanguages => "El título, Editor e ícono pueden cambiar según el idioma seleccionado.";
    public string AvailableLanguages => "Idiomas";
    public string AppTitle => "Título";
    public string Publisher => "Editor";
    public string Security_Title => "Seguridad del programa";
    public string Security_Level => "Evaluación";
    public string Security_FileSystemPermissions => "Permisos del sistema de archivos";
    public string Security_AcidSignature => "Firma ACID";
    public string Security_Safe => "Seguro";
    public string Security_Unsafe => "No seguro";
    public string Security_Dangerous => "Peligroso";
    public string Security_Unavailable => "No disponible";
    public string Security_Details => "Servicios autorizados ({0}): {1}";

    public string Lng_AmericanEnglish => "Inglés EE.UU.A.";
    public string Lng_BritishEnglish => "Inglés";
    public string Lng_CanadianFrench => "Francés de Canadá";
    public string Lng_Dutch => "Holandés";
    public string Lng_French => "Francés";
    public string Lng_German => "Alemán";
    public string Lng_Italian => "Italiano";
    public string Lng_Japanese => "Japonés";
    public string Lng_Korean => "Coreano";
    public string Lng_LatinAmericanSpanish => "Español Latinoamericano";
    public string Lng_Portuguese => "Portugués";
    public string Lng_Russian => "Ruso";
    public string Lng_SimplifiedChinese => "Chino Simplificado";
    public string Lng_Spanish => "Español";
    public string Lng_TraditionalChinese => "Chino Tradicional";
    public string Lng_BrazilianPortuguese => "Portugués Brasilero";
    public string Lng_Unknown => "Desconocido";

    public string SettingsView_Title => "Configuraciones";
    public string SettingsView_Button_Apply => "Aplicar";
    public string SettingsView_Button_Cancel => "Cancelar";
    public string SettingsView_Button_Reset => "Valores Predeterminados";
    public string SettingsView_GroupBoxKeys => "Llaves";
    public string SettingsView_Title_KeysEffectiveFilePath => "Ruta Actual";
    public string SettingsView_Title_KeysCustomFilePath => "Ruta personalizada";
    public string SettingsView_Title_KeysDownloadUrl => "URL de descarga";
    public string KeysValidation_MissingFile => "No se encontró ningún archivo.";
    public string KeysValidation_ValidEntries => "Válido ({0} entradas).";
    public string KeysValidation_MissingMasterKeys => "Claves maestras que faltan: {0}.";
    public string CnmtOverview_BaseTitleId => "ID del título base";
    public string CnmtOverview_MasterKey => "Clave maestra necesaria";
    public string CnmtOverview_MinimumApplicationVersion => "Versión mínima de la aplicación (DLC)";
    public string CnmtOverview_Distribution => "Distribución";
    public string KeysValidation_InvalidMasterKeys => "Claves maestras no válidas: {0}.";
    public string KeysValidation_InvalidLines => "Líneas con formato incorrecto: {0}.";
    public string KeysValidation_EmptyFile => "El archivo no contiene entradas válidas.";
    public string KeysValidation_FirmwareEstimate => "Revisión válida más alta: {0} — admite contenido hasta el firmware {1}.";
    public string KeysValidation_UnsupportedMasterKeys => "Se detectó una nueva revisión de clave maestra: {0}. Esta versión del programa aún no puede validarla ni asociarla a un firmware; es necesario actualizar la aplicación.";
    public string SettingsView_ToolTip_Keys => """
                                               Las llaves son necesarias para poder abrir archivos del formato Nintendo Switch encriptados (XCI, NSP, ...).
                                               Cada archivo oficial con formato Nintendo Switch está encriptado con las llaves específicas del firmware con que fueron construidos.

                                               Asegúrese de contar con el archivo de llaves «prod.keys» más actualizado, para poder abrir archivos con el formato Nintendo Switch sin errores.

                                               El archivo deberá contener una llave por línea, con el formato «NOMBRE_LLAVE = VALOR_HEXADECIMAL».
                                               """ + "\n\n" + Keys_CopyToSwitchHelp;
    public string SettingsView_ToolTip_ProdKeys => """
                                                   Este archivo contiene las llaves comunes a todas las consolas Switch.  Este archivo se requiere para poder leer el contenido de títulos encriptados.
                                                   NXFileViewer buscará por éste archivo en las siguientes rutas en orden:
                                                       1. La ruta definida en esta configuración.
                                                       2. La carpeta donde se encuentra el programa.
                                                       3. La carpeta «%UserProfile%\\.switch»

                                                   Los archivos de claves se descargan solo mediante los botones de descarga de la pestaña Claves.
                                                   Nunca se descargan claves automáticamente al iniciar el programa.
                                                   """;

    public string SettingsView_ToolTip_TitleKeys => """
                                                    Alternativamente se puede indicar la ruta de un archivo que contenga las llaves específicas de juegos.
                                                    NXFileViewer buscará por éste archivo en las siguientes rutas en orden:
                                                        1. La ruta definida en esta configuración.
                                                        2. La carpeta donde se encuentra el programa.
                                                        3. La carpeta «%UserProfile%\\.switch»

                                                    Los archivos de claves se descargan solo mediante los botones de descarga de la pestaña Claves.
                                                    Nunca se descargan claves automáticamente al iniciar el programa.
                                                    """;

    public string SettingsView_LogFileRetention => "Conservar registros (1–100 inicios)";
    public string SettingsView_LogLevel => "Nivel de depuración";
    public string SettingsView_ToolTip_LogLevel => "El nivel de depuración indica el mínimo nivel de registros a crear en la bitácora de eventos.";
    public string SettingsView_CheckBox_AlwaysReloadKeysBeforeOpen => "Siempre recargar las llaves antes de abrir un archivo";
    public string SettingsView_CheckBox_InjectTicketKeys => "Inyectar llaves desde los archivos de tiquetes (*.tik)";
    public string SettingsView_Title_Language => "Idioma";
    public string SettingsView_Title_Theme => "Tema";
    public string SettingsView_Title_NczOptions => "Configuraciones NSZ/XCZ";

    public string SettingsView_ToolTip_NczBlockLessCompression => """
                                                                  Los archivos NSZ o XCZ están compuestos por archivos del tipo NCZ que a su vez son archivos NCA comprimidos.
                                                                  Los archivos NCZ se pueden comprimir con y sin el método de compresión por bloques, lo que hace la lectura aleatoria de datos imposible.
                                                                  Por lo tanto, si el archivo es grande y se requiere extraer un pedazo pequeño cercano al final del archivo, será necesario descomprimirlo completamente.
                                                                  Por ende, archivos grandes pueden tomar un tiempo en ser abiertos.
                                                                  Se exhorta usar compresión por bloques para archivos grandes.
                                                                  El no seleccionar la opción «Permitir abrir archivos NCZ sin método de compresión de bloques», no afectará las características de verificación de integridad.
                                                                  """;

    public string SettingsView_CheckBox_NczOpenBlocklessCompression => "Permitir abrir archivos NCZ sin método de compresión de bloques";
    public string SettingsView_Title_Integrity => "Integridad";
    public string SettingsView_CheckBox_IgnoreMissingDeltaFragments => "Ignorar fragmentos delta perdidos";
    public string SettingsView_ToolTip_IgnoreMissingDeltaFragments => $"""
                                                                      Los archivos de parches pueden contener archivos completos de actualización o archivos de actualización incrementales (conocidos como «{ContentType.DeltaFragment}»).
                                                                      Dichos fragmentos no son obligatorios para la actualización de un aplicativo y algunas veces son removidos.
                                                                      Seleccione ésta opción si desea ignorar que los fragmentos «{ContentType.DeltaFragment}» no existen durante la verificación de integridad.
                                                                      """;

    public string SettingsView_Miscellaneous => "Misceláneos";
    public string SettingsView_ToolTip_OpenKeysLocation => "Abrir ubicación del archivo.";
    public string SettingsView_ToolTip_BrowseKeys => "Buscar...";
    public string SettingsView_ToolTip_DownloadKeys => "Descargar del URL indicado.";

    public string BrowseKeysFile_ProdTitle => "Seleccionar archivo de llaves «prod.keys»";
    public string BrowseKeysFile_TitleTitle => "Seleccionar archivo de llaves «title.keys»";
    public string BrowseKeysFile_Filter => "Archivos de llaves (*.keys)|*.keys|Todos los archivos (*.*)|*.*";

    public string SuspiciousFileExtension => "La extensión del archivo «{0}» no parece ser válida, Se esperaba «{1}» o «{2}».";
    public string DragMeAFile => "Arrastre aquí un archivo soportado 8-)";
    public string MultipleFilesDragAndDropNotSupported => "No se soporta arrastrar y soltar múltiples archivos, sólo se abrirá el primer archivo.";

    public string CnmtOverview_Title => "Información del Paquete";
    public string CnmtOverview_TitleId => "ID del título";
    public string CnmtOverview_ContentType => "Tipo";
    public string CnmtOverview_TitleVersion => "Versión";
    public string CnmtOverview_MinimumSystemVersion => "Versión mínima del sistema";
    public string CnmtOverview_BuildID => "Build ID";
    public string CnmtOverview_BuildID_NotAvailableBecauseSectionIsSparse => "No disponible (poco contenido)";
    public string CnmtOverview_IsDemo => "Demo";

    public string ContextMenu_SaveImage => "Guardar...";
    public string CopyTitleImageError => "Error al copiar imagen de título: {0}";
    public string SaveTitleImageError => "Error al guardar imagen de título: {0}";

    public string SaveDialog_Title => "Guardar como";
    public string SaveDialog_ImageFilter => "Imagen";
    public string SaveDialog_AnyFileFilter => "Archivo";
    public string SaveFile_Error => "Error al guardar archivo: {0}";

    public string ContextMenu_CopyImage => "Copiar";

    public string TabOverview => "Descripción";
    public string TabContent => "Contenido";
    public string GroupBoxStructure => "Estructura";
    public string GroupBoxProperties => "Propiedades";

    public string ContextMenu_ShowItemErrors => "Mostrar errores...";
    public string ContextMenu_SaveSectionItem => "Guardar sección de contenido...";
    public string ContextMenu_SaveDirectoryItem => "Guardar directorio...";
    public string ContextMenu_SaveFileItem => "Guardar Archivo...";
    public string ContextMenu_SavePartitionFileItem => "Guardar archivo de partición...";
    public string ContextMenu_SaveNcaFileRaw => "Guardar archivo NCA sin procesar...";
    public string ContextMenu_SaveNcaFilePlaintext => "Guardar archivo NCA en texto plano...";

    public string SettingsLoadingError => "Error al cargar configuraciones: {0}";
    public string SettingsSavingError => "Error al guardar configuraciones: {0}";

    public string LoadingError_DiskFull => "No hay suficiente espacio en disco para cargar o extraer el archivo. Libere espacio en la unidad de la carpeta temporal e inténtelo de nuevo. La carga se ha detenido.";
    public string LoadingError_Failed => "Error al cargar el archivo «{0}»: {1}";
    public string LoadingError_FailedToCheckIfXciPartitionExists => "Error al verificar que la partición XCI existe: {0}";
    public string LoadingError_FailedToOpenXciPartition => "Error al abrir la partición XCI: {0}";
    public string LoadingError_FailedToLoadXciContent => "Error al abrir el contenido XCI: {0}";
    public string LoadingError_FailedToOpenPartitionFile => "Error al abrir el archivo de partición: {0}";
    public string LoadingError_FailedToLoadNcaFile => "Error al cargar el archivo NCA: {0}";
    public string LoadingError_FailedToLoadPartitionFileSystemContent => "Error al cargar contenido de la partición de sistema de archivos: {0}";
    public string LoadingError_FailedToCheckIfSectionCanBeOpened => "Error al verificar si la sección puede ser abierta: {0}";
    public string LoadingError_FailedToOpenNcaSectionFileSystem => "Error al abrir el contenido de la sección NCA «{0}»: {1}";
    public string LoadingError_FailedToLoadSectionContent => "Error al cargar el contenido de la sección: {0}";
    public string LoadingError_FailedToGetFileSystemDirectoryEntries => "Error al cargar las entradas de archivo del directorio de sistema: {0}";
    public string LoadingError_FailedToOpenNacpFile => "Error al abrir el archivo NACP: {0}";
    public string LoadingError_FailedToLoadNacpFile => "Error al cargar el archivo NACP: {0}";
    public string LoadingError_FailedToOpenCnmtFile => "Error al abrir el archivo CNMT: {0}";
    public string LoadingError_FailedToLoadCnmtFile => "Error al cargar el archivo CNMT: {0}";
    public string LoadingError_FailedToLoadNcaContent => "Error al cargar el contenido NCA: {0}";
    public string LoadingError_FailedToLoadDirectoryContent => "Error al cargar el contenido del directorio: {0}";
    public string LoadingError_FailedToLoadIcon_Log => "Error al cargar el ícono: {0}";
    public string LoadingError_NcaFileMissing_Log => "No existe La entrada NCA «{0}» del tipo «{1}».";
    public string LoadingError_NoCnmtFound_Log => "¡No se encontró entrada CNMT!";
    public string LoadingError_NacpFileMissing_Log => "¡No se encontró el archivo NACP «{0}!";
    public string LoadingError_NcaMissingSection_Log => "A el contenido NCA del tipo «{0}» le falta la sección del tipo «{0}».";
    public string LoadingError_MainFileMissing_Log => "¡No se encontró el archivo «{0}»!";
    public string LoadingError_IconMissing_Log => "No se encuentra el archivo de ícono «{0}».";
    public string LoadingError_XciSecurePartitionNotFound_Log => "¡No se encontró la partición segura XCI!";
    public string LoadingError_FailedToGetNcaSectionFsHeader => "Error al obtener el encabezado de sistema NCA para la sección «{0}»: {1}";
    public string LoadingError_FailedToOpenMainFile => "Error al abrir el Archivo Principal: {0}";
    public string LoadingError_FailedToLoadMainFile => "Error al cargar el Archivo Principal: {0}";
    public string LoadingError_FailedToOpenNpdmFile => "No se pudo abrir main.npdm: {0}";
    public string LoadingError_FailedToLoadNpdmFile => "No se pudo analizar main.npdm: {0}";
    public string LoadingError_FailedToLoadTicketFile => "Error al cargar el archivo de tiquete: {0}";
    public string LoadingError_FailedToLoadTitleIdKey => "Error al cargar el ID de Título desde el archivo de tiquete «{0}»: {1}";
    public string LoadingError_NczBlocklessCompressionDisabled => "La apertura de archivos NCZ con compresión sin bloques está deshabilitada en las configuraciones.";

    public string LoadingInfo_TitleIdKeySuccessfullyInjected => "Se encontró la llave de título ID «{0}={1}» en el archivo de tiquete «{2}», Se adicionó satisfactoriamente al conjunto de llaves.";
    public string LoadingWarning_TitleIdKeyReplaced => "Se encontró la llave de título ID «{0}={1}» en el archivo de tiquete «{2}», se ha usado como reemplazo de la llave de título ID «{0}={2}» que había en el conjunto de llaves.";
    public string LoadingDebug_TitleIdKeyAlreadyExists => "Se encontró la llave de título ID «{0}={1}» en el archivo de tiquete «{2}», y ya estaba registrada en el conjunto de llaves existente.";

    public string KeysFileUsed => "«{0}» archivo utilizado: {1}";
    public string NoneKeysFile => "[ninguno]";

    public string Status_DownloadingFile => "Descargando el archivo «{0}»...";
    public string Log_DownloadingFileFromUrl => "Descargando «{0}» desde el URL «{1}»...";
    public string Log_FileSuccessfullyDownloaded => "Archivo «{0}» descargado correctamente.";
    public string Log_FailedToDownloadFileFromUrl => "Error al descargar «{0}» desde el URL «{1}»: {2}";

    public string ToolTip_PatchNumber => "Número de parche {0}";
    public string Log_OpeningFile => "=====> {0} <=====";
    public string MainModuleIdTooltip => "También conocido como «Build ID» (or BID).";
    public string ATaskIsAlreadyRunning => "Ya existe una tarea ejecutándose...";
    public string FileInfo_Title => "Archivo";
    public string Title_FileInfo_FileType => "Tipo";
    public string Title_FileInfo_Compression => "Compresión";
    public string SelectedContentVerification => "Verificación del contenido seleccionado";
    public string PackageIntegrity => "Integridad del paquete";
    public string Title_FileInfo_Integrity => "Integridad";
    public string ToolTip_NcasIntegrity => $"""
                                           Una verificación de integridad consiste en verificar la integridad de cada NCA (o NCZ).

                                           El resultado de la Verificación de Integridad puede ser uno de los siguientes:
                                           - {NcasIntegrity_NoNca}: No se encuentra archivo NCA.
                                           - {NcasIntegrity_Unchecked}: Verificación de Integridad no realizada.
                                           - {NcasIntegrity_InProgress}: Verificación de Integridad en progreso.
                                           - {NcasIntegrity_Original}: Todos los NCAs son originales (las firmas son correctas).
                                           - {NcasIntegrity_Incomplete}: Todos los NCAs son originales, sin embargo, algunos no pueden ser encontrados.
                                           - {NcasIntegrity_Modified}: Por lo menos un NCA ha sido modificado (la firma no es correcta pero el hash es correcto).
                                           - {NcasIntegrity_Corrupted}: Por lo menos un NCA está corrupto (el hash es inválido).
                                           - {NcasIntegrity_Error}: Ha ocurrido un error durante la verificación de Integridad.

                                           Los detalles del análisis de cada NCA se encuentran en la ficha «{TabContent}».
                                           """;

    public string AvailableContents => "Contenidos:";
    public string MultiContentPackageToolTip => "El paquete actual consta de múltiples contenidos (se detectaron «{0}»).";

    public string NcasIntegrity_Error_NcaMissing => "La integridad del NCA «{0}» no puede ser verificada, No existe el NCA.";
    public string NcasIntegrity_Error_Log => "Error al verificar la integridad de los NCAs: {0}";
    public string NcaIntegrity_GetOriginalNcaError => "Error al obtener el NCA original: {0}";
    public string NcaIntegrity_GetOriginalNcaError_Log => "Error al obtener el NCA original del NCA «{0}»: {1}";

    public string NcaHeaderSignature_Valid_Log => "La firma del encabezado del NCA «{0}» es inválida.";
    public string NcaHeaderSignature_Invalid => "La verificación de la firma del encabezado del NCA falló con el código de estado «{0}».";
    public string NcaHeaderSignature_Invalid_Log => "La verificación de la firma del NCA «{0}» falló con el código de estado «{1}».";
    public string NcaHeaderSignature_Error => "Error al verificar el encabezado de la firma NCA: {0}.";
    public string NcaHeaderSignature_Error_log => "Error al verificar la firma del encabezado NCA «{0}»: {1}";

    public string NcaHash_VerificationStart_Log => ">>> Verificación del hash de los NCAs ha iniciado...";
    public string NcaHash_VerificationEnd_Log => ">>> Verificación del hash de los NCAs ha terminado.";
    public string NcaHash_NcaItem_CantExtractHashFromName => "Error al extraer el has esperado del nombre del NCA.";
    public string NcaHash_CantExtractHashFromName_Log => "Error al extraer el has esperado del nombre del NCA «{0}».";
    public string NcaHash_Valid_Log => "El hash del NCA «{0}» no es válido.";
    public string NcaHash_NcaItem_Invalid => "El hash es inválido.";
    public string NcaHash_Invalid_Log => "El hash del NCA «{0}» no es válido.";
    public string NcaHash_NcaItem_Exception => "Error al verificar el hash: {0}";
    public string NcaHash_Exception_Log => "Error al verificar el hash del NCA «{0}»: {1}";
    public string NcaHash_ProgressText => "Verificando el hash del NCA {0}/{1}...";

    public string CancelAction => "Cancelar";
    public string Status_Ready => "Completado.";
    public string LoadingFile_PleaseWait => "Por favor espere, Cargando...";

    public string NcasIntegrity_NoNca => "Sin NCA";
    public string NcasIntegrity_Unchecked => "No verificado";
    public string NcasIntegrity_InProgress => "En progreso";
    public string NcasIntegrity_Original => "Original";
    public string NcasIntegrity_Incomplete => "Incompleto";
    public string NcasIntegrity_Modified => "Modificado";
    public string NcasIntegrity_Corrupted => "Corrupto";
    public string NcasIntegrity_Error => "Error";
    public string NcasIntegrity_Unknown => "Desconocido";

    public string Status_SavingFile => "Guardando archivo «{0}»...";

    public string KeysLoading_Starting_Log => ">>> Cargando llaves...";
    public string KeysLoading_Successful_Log => ">>> Llaves cargadas.";
    public string KeysLoading_UnusedKey_Log => "Información: esta versión del programa no utiliza la clave adicional «{0}».";
    public string KeysLoading_Error => "Error al cargar llaves: {0}.";
    public string WarnNoProdKeysFileFound => "No se encontró el archivo «prod.keys».";
    public string InvalidSetting_KeysFileNotFound => "El archivo de llaves «{0}» definido en las configuraciones, no existe.";
    public string InvalidSetting_BufferSizeInvalid => "El tamaño de Buffer «{0}» definido en las configuraciones no es un valor válido, debe ser mayor a 0.";
    public string InvalidSetting_LanguageNotFound => "El idioma «{0}» definido en las configuraciones no existe.";

    public string ToolTip_KeyMissing => "No existe La llave «{0}» del tipo «{1}».";

    public string MenuItem_CopyTextToClipboard => "Copiar";
    public string ContextMenu_OpenFileLocation => "Abrir ubicación del archivo...";
    public string Log_ClearView => "Limpiar vista";
    public string OpenFileLocation_Failed_Log => "Error al abrir la ubicación del archivo «{0}»: {1}";
    public string SettingsView_TitlePageUrl => "URL de la página de Títulos";
    public string SettingsView_TitleInfoApiUrl => "URL de API de información de títulos";
    public string SettingsView_TitleInfoProvider => "Fuente de nombres de títulos";
    public string SettingsView_TitleDbRepository => "Fuente de TitleDB";
    public string SettingsView_TitleDbRegion => "Región / idioma TitleDB";
    public string SettingsView_TitleDbCacheTip => "TitleDB se guarda localmente y se actualiza a diario. La caché sigue disponible si el servicio falla. Los títulos ausentes también se buscan en US.en.";
    public string BatchIntegrity_FileType => "Tipo de archivo";
    public string BatchIntegrity_PackageType => "Tipo de paquete";
    public string BatchIntegrity_ShowOnlyErrors => "Mostrar solo archivos defectuosos";
    public string OpenTitleWebPage_Failed => "Error al abrir la página Web de títulos: {0}";

    public string Log_DownloadFileCanceled => "Descarga cancelada.";
    public string Log_SaveToDirCanceled => "Guardado de directorio cancelado.";
    public string Log_SaveFileCanceled => "Guardado de archivo cancelado.";
    public string Log_SaveStorageCanceled => "Guardado de almacenamiento cancelado.";
    public string Log_NcasIntegrityCanceled => "Verificación de Integridad de NCAs cancelada.";

    public string RenamingTool_TargetDirectory => "Carpeta de destino (vacío = carpeta actual)";
    public string RenamingTool_FolderTip => "Use / para carpetas, por ejemplo DLC/{WTitle}.{Ext:L}.";
    public string RenamingTool_OldName => "Nombre anterior";
    public string RenamingTool_NewName => "Nombre nuevo";
    public string RenamingTool_StatusError => "Error";
    public string RenamingTool_StatusUnchanged => "Sin cambios";
    public string RenamingTool_StatusSimulation => "Simulación";
    public string RenamingTool_StatusRenamed => "Renombrado";
    public string RenamingTool_BatchResult => "{0:N0}/{1:N0} archivos renombrados · {2:N0} errores";
    public string RenamingTool_WindowTitle => "Herramienta de renombrado";
    public string Naming_Manual => "Manual";
    public string Naming_Edit => "Editar…";
    public string Naming_Variables => "Variables disponibles";
    public string Naming_AllowedVariables => "Variables permitidas para este patrón:";
    public string RenamingTool_Patterns => "Patrones";
    public string RenamingTool_ApplicationPattern => "Patrón de aplicativo";
    public string RenamingTool_PatchPattern => "Patrón de parche";
    public string RenamingTool_AddonPattern => "Patrón de adiciones";
    public string RenamingTool_SuperPattern => "Paquetes combinados (SuperNSP / SuperXCI)";
    public string RenamingTool_MultiPattern => "Paquetes multijuego / colecciones de DLC";
    public string RenamingTool_ToolTip_MultiPattern => "Para varios juegos o colecciones solo de DLC. Variables: GameCount, UpdateCount, DlcCount y Ext. Ejemplo: MultiPaket (2G+3U+5D).nsz";
    public string RenamingTool_ToolTip_SuperPattern => "Para un juego con juego base y/o actualizaciones y DLC opcionales. Juegos distintos y colecciones solo de DLC utilizan el patrón Multi.";
    public string RenamingTool_InputPath => "Ruta con archivos";
    public string RenamingTool_FileFilters => "Filtros";
    public string RenamingTool_ToolTip_Patterns =>
        $$"""
         Carpeta de destino y subcarpetas:
           Si el destino está vacío, se usa la carpeta actual del archivo.
           Separe las subcarpetas con /, por ejemplo:
             DLC/{WTitle}.{Ext:L}
             {WAppTitle}/DLC/{WTitle}.{Ext:L}
           Use carpetas relativas; no se permiten rutas absolutas ni .. .
           La simulación muestra rutas completas sin crear carpetas.
           Al renombrar se crean carpetas sin sobrescribir archivos existentes.

         Sintáxis de las llaves:
            {<Llave>[:<Formato>]}

         El formato opcional puede ser:
         - U: Mayúsculas
         - L: Minúsculas

         Ejemplos:
           {Title} => Título original
           {Title:U} => Título en mayúsculas

         Llaves soportadas:
           GameCount = cantidad de juegos base (G), UpdateCount = cantidad de actualizaciones (U), DlcCount = cantidad de DLC (D). PackageVerNum = versión máxima del juego/actualizaciones; excluye versiones de DLC.

           • TitleId:
              - El identificador del contenido.
           • AppId:
              - El identificador  correspondiente a {{nameof(ContentMetaType.Application)}} (para los contenidos {{nameof(ContentMetaType.Application)}}, éste valor es igual a {TitleId}).
           • PatchId:
              - Si el contenido es {{nameof(ContentMetaType.Application)}}, este valor será igual al identificador del contenido correspondiente {{nameof(ContentMetaType.Patch)}}, o de lo contrario cero.
           • PatchNum:
              - Si el contenido es una {{nameof(ContentMetaType.Application)}}, normalmente el valor es 0.
              - Si el contenido es un {{nameof(ContentMetaType.Patch)}}, el valor corresponde al número del parche.
              - Si el contenido es un {{nameof(ContentMetaType.AddOnContent)}}, el valor corresponde al número de adición del parche.
           • Title:
              - El primer título de los títulos declarados.
              - Este valor existe solo en contenidos del tipo {{nameof(ContentMetaType.Application)}} o {{nameof(ContentMetaType.Patch)}}, pero no para los tipos {{nameof(ContentMetaType.AddOnContent)}}.
           • Ext:
              - La extensión correspondiente al tipo de archivo detectado.
           • VerNum:
              - El número de versión del contenido.
           • VerDsp:
              - La versión a mostrar.
           • WTitle:
              - El título consultado desde la Internet.
           • WAppTitle:
              - El título de la {{nameof(ContentMetaType.Application)}} correspondiente, consultado desde la Internet.

         Utilice las secuencias \{ o \} para escribir caracteres literales { o }.
         """;
    public string RenamingTool_ToolTip_BasePattern => $"El patrón a utilizar para contenidos del tipo {nameof(ContentMetaType.Application)}.";
    public string RenamingTool_ToolTip_PatchPattern => $"El patrón a utilizar para contenidos del tipo {nameof(ContentMetaType.Patch)}.";
    public string RenamingTool_ToolTip_AddonPattern => $"El patrón a utilizar para contenidos del tipo {nameof(ContentMetaType.AddOnContent)}.";
    public string RenamingTool_Button_Cancel => "Cancelar";
    public string RenamingTool_Button_Rename => "Renombrar";
    public string RenamingTool_GroupBoxInput => "Archivos origen";
    public string RenamingTool_GroupBoxNamingSettings => "Confirmación de nombrado";
    public string RenamingTool_BrowseDirTitle => "Seleccione una carpeta";
    public string RenamingTool_GroupBoxOutput => "Resultado";
    public string RenamingTool_Miscellaneous => "Reemplazar caracteres no permitidos";
    public string RenamingTool_InvalidWindowsCharReplacement => "Carácter para reemplazar símbolos inválidos:";
    public string RenamingTool_ReplaceWhiteSpaceChars => "Reemplazar espacios en blanco";
    public string RenamingTool_Whitespace => "Espacios en blanco";
    public string RenamingTool_CompatibilityReplacements => "Compatibilidad con programas antiguos";
    public string RenamingTool_DuplicateDestination => "Varios archivos tienen la misma ruta de destino.";
    public string RenamingTool_DestinationExists => "Ya existe un archivo o una carpeta en el destino.";
    public string RenamingTool_ReplacementSymbolsTip => "∅ = eliminar carácter, ␣ = espacio";
    public string RenamingTool_ReplaceWhiteSpaceCharsWith => "Reemplazar espacios en blanco con:";
    public string RenamingTool_Simulation => "Simular";
    public string RenamingTool_AutoCloseOpenedFile => "Cerrar archivos abiertos";
    public string RenamingTool_IncludeSubDirectories => "Incluir subcarpetas";
    public string RenamingTool_ContentTypeNotSupported => "No se soporta contenido del tipo «{0}».";
    public string RenamingTool_SuperPackageNotSupported => "Tipos de contenido no compatibles en el paquete combinado.";
    public string RenamingTool_LogNbFilesToRename => ">>> faltan {0} archivo(s) para renombrar...";
    public string RenamingTool_LogSimulationMode => $"[SIMULACIÓN] ";
    public string RenamingTool_LogFileRenamed => $"• {{0}}Archivo renombrado{Environment.NewLine}\tde: «{{1}}» a: {Environment.NewLine}\t«{{2}}».";
    public string RenamingTool_LogFileAlreadyNamedProperly => "• {0}«{1}» Ya tenían el nombre seleccionado.";
    public string RenamingTool_LogFailedToRenameFile => "• {0}«{1}»Renombrado fallido: {2}";
    public string RenamingTool_LogRenamingFailed => "Renombrado fallido: {0}";
    public string RenamingTool_BadInvalidFileNameCharReplacement => "La cadena para renombrar «{0}» Contiene el carácter inválido «{1}».";

    public string Exception_UnexpectedDelimiter => "Delimitador inválido {0} se encontró en la posición {1}, cámbielo por {2}{0}.";
    public string Exception_EndDelimiterMissing => "No se encuentra el delimitador final {0}.";
    public string FileRenaming_PatternKeywordUnknown => "La llave «{0}» es desconocida, las llaves permitidas son: «{1}».";
    public string FileRenaming_EmptyPatternNotAllowed => "El patrón no puede estar vacío.";
    public string FileRenaming_PatternKeywordNotAllowed => "No se permite la llave «{0}» en patrones del tipo «{1}».";
    public string FileRenaming_StringOperatorUnknown => "No se reconoce el operador «{0}» los operadores permitidos son: «{1}».";
    public string FileRenaming_EmptyDirectoryNotAllowed => "La carpeta origen no puede estar vacía.";
    public string Window_Tip_Title => "Consejo";
    public string Nsz_Installed => "Plugin NSZ instalado";
    public string Nsz_CustomExecutable => "Ejecutable personalizado";
    public string Settings_AutoVerifyBatchDrop => "Archivos arrastrados a lotes";
    public string Settings_AutoVerifyBatchDropTip => "Se aplica a varios archivos, carpetas, selecciones mixtas y archivos individuales arrastrados a la pestaña de lotes. Carga y verifica la integridad de los archivos. La verificación se puede cancelar.";
    public string Settings_AutoVerifyProgram => "Archivos abiertos en el programa";
    public string Settings_AutoVerifyProgramTip => "Se aplica a Abrir archivo y a archivos individuales arrastrados al programa. La verificación comienza tras la carga y se puede cancelar. Los lotes y el historial mantienen su funcionamiento.";
    public string Settings_AutoVerifyWindows => "Archivos abiertos desde Windows";
    public string Settings_AutoVerifyWindowsTip => "Se aplica al doble clic, Abrir con y a una ruta de archivo al iniciar el programa. Es independiente de la apertura dentro del programa.";
    public string Settings_GroupGeneral => "General";
    public string Settings_GroupHistory => "Historial";
    public string Settings_GroupTitleInfo => "Información de títulos";
    public string Settings_GroupLogging => "Registro";
    public string Settings_AutoVerifyTitle => "Verificación automática de integridad";
    public string BatchHistory_RetentionTip => "El límite afecta inmediatamente al historial mostrado. Al guardar el siguiente lote se conservan solo las entradas más recientes hasta ese límite. Los archivos comprobados no se eliminan.";
    public string Settings_Program => "Programa";
    public string Nsz_PhaseSource => "Verificar origen";
    public string Nsz_PhaseLayout => "Comprobando y corrigiendo las particiones XCZ…";
    public string Nsz_PhaseOutput => "Verificar resultado";
    public string Nsz_PhasePublish => "Guardar resultado";
    public string Batch_IncludeArchives => "Incluir ZIP / 7z";
    public string Batch_Scan => "Escanear archivos";
    public string Batch_VerifyAll => "Verificar todos";
    public string File_SaveBackupSuspected => "Copia de partida guardada (probable)";
    public string Mtp_Title => "MTP";
    public string Mtp_General => "MTP general";
    public string Mtp_MemoryBuffer => "Búfer de lectura RAM (1 MiB por archivo)";
    public string Mtp_Tip => "Conecta la Switch por USB y activa MTP en Sphaira. Abre el dispositivo y selecciona microSD, Contents, un archivo o una carpeta. Los contenidos compatibles se copian a la caché elegida. La Switch no se modifica. El contenido SD requiere las claves correspondientes.";
    public string Mtp_Devices => "Actualizar dispositivos";
    public string Mtp_Select => "Usar selección";
    public string Mtp_SelectContent => "Selecciona un archivo o una carpeta de contenido del dispositivo.";
    public string Mtp_Listing => "MTP: leyendo carpeta…";
    public string Mtp_NoFiles => "No hay archivos compatibles en esta selección.";
    public string Mtp_NoDevice => "No hay elementos. Comprueba la conexión MTP o actualiza los dispositivos.";
    public string Mtp_Copying => "MTP: copiando {0} — archivo {1}/{2} — {3:N0}/{4:N0} bytes";
    public string Mtp_Cache => "Caché para la copia local";
    public string Archive_Reading => "Leyendo archivo: {0}";
    public string Archive_Extracting => "Extrayendo / copiando: {0} — archivo {1}/{2} — {3:N0}/{4:N0} bytes";
    public string Batch_GroupFiles => "Agrupar por carpeta / archivo";
    public string Batch_MultiPackageDetails => "Mostrar u ocultar paquetes incluidos";
    public string File_SaveBackup => "Copia de partida guardada";
    public string File_MissingKeysHeader => "Claves faltantes";
    public string File_MissingTitleKeysHeading => "Faltan claves de título (ticket / title.keys)";
    public string File_MissingTitleKeyEntry => "Falta clave de título · Rights ID: {0}";
    public string File_MissingTitleKeysHelp => "Las claves de título corresponden al Rights ID indicado y proceden del ticket (.tik) correspondiente o de title.keys. Una master key más reciente en prod.keys no las sustituye. Compruebe el ticket y, cuando corresponda, active la inyección de claves desde tickets.";
    public string File_MissingSystemKeysHelp => "Para claves de sistema o consola faltantes, compruebe los nombres concretos en los archivos utilizados (por ejemplo prod.keys). Una revisión alta de master key no garantiza que estén todas las claves necesarias.";
    public string File_MissingKeys => "Faltan claves necesarias. Algunos contenidos no se pueden leer completamente.";
    public string File_CopyMissingKeys => "Copiar nombres de claves faltantes";
    public string Keys_ProgramFolder => "Carpeta del programa";
    public string Keys_SharedFolder => "Perfil de usuario (.switch)";
    public string Keys_InUse => "En uso";
    public string Keys_DownloadAll => "Descargar claves";
    public string Keys_DownloadHost => "IP / nombre del servidor";
    public string Keys_DownloadHostTip => "{IP} en las URL se sustituye por esta dirección. Destino: ruta personalizada si está definida; si no, carpeta del programa.";
    public string Keys_CopyToSwitchHelp => $@"Opcional: copia los archivos prod.keys y, si está disponible, title.keys utilizados actualmente a %USERPROFILE%\.switch. Los programas y otras instalaciones de {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} compatibles con esta ubicación compartida pueden usarlos allí. Las instalaciones portátiles pueden conservar sus claves en su propia carpeta; una copia adicional no aporta capacidad de descifrado adicional. Los originales se conservan. Los cambios posteriores no se sincronizan automáticamente. Se solicita confirmación antes de reemplazar archivos existentes.";
    public string Keys_CopyToSwitch => @"Copiar claves actuales a %USERPROFILE%\.switch";
    public string Keys_ReplaceShared => "¿Reemplazar claves existentes? Se conservarán los archivos originales.";
    public string Keys_SharedCopied => "Claves disponibles en la carpeta compartida .switch.";
    public string Batch_ScanAndVerify => "Escanear archivos y verificar integridad";
    public string Mtp_Direct => "Leer directamente (experimental; si no, caché local)";
    public string Mtp_DirectTip => "Sin copia previa para NSP/NSZ, XCI/XCZ y NCA individuales. Windows puede usar caché interna; los saltos pueden tardar y no se pueden cancelar mientras están bloqueados. Use caché local para archivos comprimidos, NAND y estructuras SD.";
    public string Mtp_DirectUnsupported => "Esta selección requiere caché local (archivo comprimido, NAND o NCA dividido). Desactive la lectura directa.";
    public string SdBatch_Title => "SD Switch: áreas para la comprobación por lotes";
    public string SdBatch_Enable => "Comprobar solo las áreas seleccionadas";
    public string SdBatch_Tip => "Se aplica al abrir toda la tarjeta SD de Switch, también por MTP. Se omiten las áreas no seleccionadas y no se copian por MTP. Los archivos o subcarpetas abiertos por separado siguen disponibles.";
    public string SdBatch_Custom => "Áreas personalizadas (una ruta por línea)";
    public string SdBatch_CustomTip => "Además de las casillas. Carpetas o archivos relativos a la raíz SD, p. ej. /atmosphere, /backup/saves o /apps/tool.nro. Elimine la línea para quitarla. No se permiten unidades, comodines ni ...";
    public string SdBatch_InvalidPath => "Ruta SD no válida:";
    public string SdBatch_SourceAuto => "Detectar automáticamente";
    public string SdBatch_SourceFolder => "Carpeta normal";
    public string SdBatch_SourceSd => "SD Switch";
    public string SdBatch_SourceTip => "Tipo de fuente por lotes, también por MTP. Auto detecta Nintendo, emuMMC o hbmenu.nro en la raíz. SD Switch aplica el filtro SD independientemente del contenido. Carpeta normal omite el filtro SD. Active el filtro en Ajustes.";
    public string Nand_DriveRefresh => "Actualizar unidades";
    public string Nand_DriveAccessDenied => $"Se detectó el disco, pero Windows denegó la lectura. Ejecute {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} como administrador y seleccione la unidad de nuevo. Acceso de solo lectura.";
    public string Associations_Title => "Asociaciones de archivos de Windows";
    public string Associations_Remove => "Eliminar asociaciones de archivos";
    public string Associations_Removed => $"Se eliminó el registro de asociaciones de {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)}. Si era la aplicación predeterminada, seleccione otra mediante Abrir con en Windows. Los menús del Explorador se eliminan por separado.";
    public string Explorer_Title => "Menú contextual del Explorador";
    public string Explorer_Tip => "Acciones File y Batch: abrir sin hashes o verificar con hashes. Para varios archivos o carpetas, solo Batch. Funciona con la aplicación cerrada. Registro clásico por usuario sin administrador. En Windows 11: Mostrar más opciones. Añada de nuevo si mueve la aplicación. Efecto inmediato.";
    public string Explorer_AddClassic => "Añadir / actualizar menú clásico";
    public string Explorer_RemoveClassic => "Eliminar menú clásico";
    public string Explorer_ModernTip => "Descarga el paquete Explorer adecuado de GitHub y comprueba su versión por separado de la aplicación. Confirme el certificado y los permisos de administrador la primera vez. Windows también puede mostrarlo en el menú clásico; no se crea un registro clásico adicional. Las versiones preliminares siguen la configuración de actualizaciones. Puede seleccionar un MSIX local para instalar sin conexión.";
    public string Explorer_AddModern => "Instalar / actualizar menú moderno";
    public string Explorer_RemoveModern => "Eliminar menú moderno";
    public string Explorer_Local => "Seleccionar MSIX local…";
    public string Explorer_Trusting => "Confirme el certificado en la ventana abierta.";
    public string Explorer_NoPackage => "No se encontró un paquete Explorer compatible en GitHub. Active las versiones preliminares si es necesario o seleccione un MSIX local.";
    public string Explorer_Done => "Integración actualizada. Si el menú no cambia, reinicie el Explorador o Windows.";
    public string Associations_Register => $"Registrar {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)}";
    public string Associations_Tip => $"Registra una identidad propia para .nsp, .nsz, .xci, .xcz y .nro con la ruta EXE actual. Después elija {(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} en Abrir con → Elegir otra aplicación → Siempre. Registre de nuevo si mueve la aplicación. Efecto inmediato.";
    public string Associations_Done => $"{(global::NxFileViewer.Avalonia.ViewerBrand.DisplayName)} registrado para .nsp, .nsz, .xci, .xcz y .nro. Elíjalo por defecto mediante Abrir con → Elegir otra aplicación → Siempre.";
    public string Home_PluginLaunchTitle => "Iniciar plugins directamente";
    public string Home_PluginLaunchTip => "Abre el programa instalado en su propia ventana.";
    public string Home_NandDescription => "Gestionar NAND, particiones y partidas";
    public string Home_NszDescription => "Comprimir y descomprimir juegos";
    public string Home_LaunchExternal => "Abrir externamente ↗";
    public string Home_NandLaunchTip => "Inicia NxNandManager con las claves configuradas. Disponible si está instalado y no hay tareas en curso.";
    public string Home_NszLaunchTip => "Inicia NSZ con las prod.keys activas. Requiere una versión GUI instalada y ninguna tarea en curso.";
}
