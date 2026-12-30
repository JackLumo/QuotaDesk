<p align="center" dir="ltr"><a href="../zh-CN/FILES.md">简体中文</a> · <a href="../en/FILES.md">English</a> · <a href="../ar/FILES.md">العربية</a> · <a href="../ja/FILES.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/FILES.md">Português (Brasil)</a></p>

# Guía de archivos · QuotaDesk

[Presentación](./README.md) · [Guía de uso](./GUIDE.md) · [Seguridad y privacidad](./SECURITY.md)

## Raíz

| Archivo | Función |
| --- | --- |
| [LICENSE](../../LICENSE) | Licencia MIT + Commons Clause 1.0 y derechos de autor |
| [.gitignore](../../.gitignore) | Exclusión de datos privados y compilaciones |

## Ventana y controles

| Archivo | Función |
| --- | --- |
| [app/Desk.xaml](../../app/Desk.xaml) | Diseño y estilos de la ventana WPF |
| [app/Desk.cs](../../app/Desk.cs) | Inicio, cuentas y consultas |
| [app/AppTray.cs](../../app/AppTray.cs) | Gestiona el icono, la ventana, los menús y la salida. |
| [app/Uninstall.cs](../../app/Uninstall.cs) | Verifica el EXE en ejecución y prepara su eliminación. |
| [app/Uninstall.ps1](../../app/Uninstall.ps1) | Comando integrado que elimina solo el EXE verificado al salir. |
| [app/Views.cs](../../app/Views.cs) | Lista, tarjetas, filtros y detalles |
| [app/Sky.cs](../../app/Sky.cs) | Recursos visuales e identificación de la ventana |

## Cuotas y suscripción

| Archivo | Función |
| --- | --- |
| [app/Bridge.cs](../../app/Bridge.cs) | Verificación de la CLI y comunicación |
| [app/Quota.cs](../../app/Quota.cs) | Lectura de cuotas y caché |
| [app/Diagnosis.cs](../../app/Diagnosis.cs) | Diagnóstico de errores y estados |
| [app/Subscription.cs](../../app/Subscription.cs) | Fechas de Plus y facturación |
| [app/Resets.cs](../../app/Resets.cs) | Créditos de restablecimiento y caducidad |
| [app/LiveUsage.cs](../../app/LiveUsage.cs) | Detección de eventos locales de uso |
| [app/LivePanel.cs](../../app/LivePanel.cs) | Aplicación de eventos al panel |
| [app/TokenReader.cs](../../app/TokenReader.cs) | Lectura de eventos de uso sin duplicados. |
| [app/TokenUsage.cs](../../app/TokenUsage.cs) | Totales y estimación del coste de la API. |
| [app/TokenPanel.cs](../../app/TokenPanel.cs) | Selección de cuentas, fechas y modelos. |
| [app/RefreshSettings.cs](../../app/RefreshSettings.cs) | Configura el intervalo y reinicia el temporizador tras el cambio. |

## Cuentas e historial

| Archivo | Función |
| --- | --- |
| [app/Desktop.cs](../../app/Desktop.cs) | Verificación del proceso y de la hora de inicio |
| [app/Switch.cs](../../app/Switch.cs) | Cambio de cuenta y recuperación |
| [app/WindowsHost.cs](../../app/WindowsHost.cs) | Detección e inicio del cliente de Windows |
| [app/AutoClose.cs](../../app/AutoClose.cs) | Solicita el cierre normal y verifica el proceso antes de forzar su cierre. Permite cancelar. |
| [app/SharedHistory.cs](../../app/SharedHistory.cs) | Valida rutas y desconecta enlaces antiguos sin uso solo a petición del usuario. |
| [app/SessionIndex.cs](../../app/SessionIndex.cs) | Abre el índice compartido en modo de solo lectura y comprueba las rutas y cabeceras. |
| [app/TaskHistory.cs](../../app/TaskHistory.cs) | Lista las tareas recientes y comprueba sus archivos y vistas previas. |
| [app/TaskPanel.cs](../../app/TaskPanel.cs) | Muestra tareas locales a petición y genera un diagnóstico sin datos de la cuenta ni del contenido. |
| [app/LocalLibrary.cs](../../app/LocalLibrary.cs) | Proyectos locales y texto en caché. |
| [app/LibraryPanel.cs](../../app/LibraryPanel.cs) | Búsqueda de tareas y lectura de texto local. |
| [app/CompressedHistory.cs](../../app/CompressedHistory.cs) | Lectura en memoria de sesiones comprimidas. |
| [app/ProjectHistory.cs](../../app/ProjectHistory.cs) | Lee identificadores, rutas y asociaciones de conversaciones. |
| [app/ProjectSettings.cs](../../app/ProjectSettings.cs) | Lee la configuración de proyectos en SQLite y JSON antiguo. |
| [app/Sidebar.cs](../../app/Sidebar.cs) | Verifica el historial y protege enlaces en uso. |

## Compilación y recursos

| Archivo | Función |
| --- | --- |
| [app/build.ps1](../../app/build.ps1) | Compilación e inclusión de recursos |
| [app/dependencies.ps1](../../app/dependencies.ps1) | Verificación e integración de las dependencias. |
| [app/THIRD-PARTY-NOTICES.txt](../../app/THIRD-PARTY-NOTICES.txt) | Licencias y avisos de terceros. |
| [app/MakeIcon.cs](../../app/MakeIcon.cs) | Generación de iconos de varios tamaños |
| [app/QuotaDesk.png](../../app/QuotaDesk.png) | Imagen original del icono |
| [app/Icons.svg](../../app/Icons.svg) | Iconos de acciones y estados |
| [app/Lake.png](../../app/Lake.png) | Fondo del lago |
| [app/Balloon.png](../../app/Balloon.png) | Ilustración del globo |

## Pruebas

| Archivo | Función |
| --- | --- |
| [qa/check.ps1](../../qa/check.ps1) | Compilación y ejecución de pruebas |
| [qa/test.cs](../../qa/test.cs) | Cuotas, caché y diagnóstico |
| [qa/tokentests.cs](../../qa/tokentests.cs) | Pruebas de totales, atribución, compresión y tarifas. |
| [qa/uitests.cs](../../qa/uitests.cs) | Interfaz, eventos y temporizador |
| [qa/switchtests.cs](../../qa/switchtests.cs) | Prueba el cambio local, la cancelación y la recuperación. |
| [qa/offlinetests.cs](../../qa/offlinetests.cs) | Prueba las esperas agotadas, los reintentos y el cambio durante una consulta bloqueada. |
| [qa/removaltests.cs](../../qa/removaltests.cs) | Prueba la eliminación sin conexión, la identidad y la conservación de datos. |
| [qa/traytests.cs](../../qa/traytests.cs) | Prueba la bandeja y la eliminación de un EXE temporal. |
| [qa/closetests.cs](../../qa/closetests.cs) | Pruebas del cierre de procesos |
| [qa/historytests.cs](../../qa/historytests.cs) | Verificación de uniones de directorios |
| [qa/sidebartests.cs](../../qa/sidebartests.cs) | Compara el índice compartido, la pertenencia a proyectos y los chats fijados. |
| [qa/projecttests.cs](../../qa/projecttests.cs) | Prueba carpetas compartidas, cambios sucesivos, protección de ajustes y la lista nativa. |

## Guías y capturas

| Archivo | Función |
| --- | --- |
| [docs/overview.png](../overview.png) | Ejemplo de lista de cuentas |
| [docs/cards.png](../cards.png) | Ejemplo de tarjetas |
| [docs/detail.png](../detail.png) | Ejemplo de detalles de cuenta |
| [docs/token-usage.png](../token-usage.png) | Consumo de tokens con datos de ejemplo. |

## Documentación por idioma

| Archivo | Función |
| --- | --- |
| [README.md](../../README.md) | Presentación · 简体中文 |
| [SECURITY.md](../../SECURITY.md) | Seguridad y privacidad · 简体中文 |
| [docs/ar/FILES.md](../ar/FILES.md) | Guía de archivos · العربية |
| [docs/ar/GUIDE.md](../ar/GUIDE.md) | Guía de uso · العربية |
| [docs/ar/README.md](../ar/README.md) | Presentación · العربية |
| [docs/ar/SECURITY.md](../ar/SECURITY.md) | Seguridad y privacidad · العربية |
| [docs/en/FILES.md](../en/FILES.md) | Guía de archivos · English |
| [docs/en/GUIDE.md](../en/GUIDE.md) | Guía de uso · English |
| [docs/en/README.md](../en/README.md) | Presentación · English |
| [docs/en/SECURITY.md](../en/SECURITY.md) | Seguridad y privacidad · English |
| [docs/es/FILES.md](./FILES.md) | Guía de archivos · Español |
| [docs/es/GUIDE.md](./GUIDE.md) | Guía de uso · Español |
| [docs/es/README.md](./README.md) | Presentación · Español |
| [docs/es/SECURITY.md](./SECURITY.md) | Seguridad y privacidad · Español |
| [docs/ja/FILES.md](../ja/FILES.md) | Guía de archivos · 日本語 |
| [docs/ja/GUIDE.md](../ja/GUIDE.md) | Guía de uso · 日本語 |
| [docs/ja/README.md](../ja/README.md) | Presentación · 日本語 |
| [docs/ja/SECURITY.md](../ja/SECURITY.md) | Seguridad y privacidad · 日本語 |
| [docs/pt-BR/FILES.md](../pt-BR/FILES.md) | Guía de archivos · Português (Brasil) |
| [docs/pt-BR/GUIDE.md](../pt-BR/GUIDE.md) | Guía de uso · Português (Brasil) |
| [docs/pt-BR/README.md](../pt-BR/README.md) | Presentación · Português (Brasil) |
| [docs/pt-BR/SECURITY.md](../pt-BR/SECURITY.md) | Seguridad y privacidad · Português (Brasil) |
| [docs/zh-CN/FILES.md](../zh-CN/FILES.md) | Guía de archivos · 简体中文 |
| [docs/zh-CN/GUIDE.md](../zh-CN/GUIDE.md) | Guía de uso · 简体中文 |
