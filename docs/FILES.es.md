<p align="center" dir="ltr"><a href="./FILES.md">简体中文</a> · <a href="./FILES.en.md">English</a> · <a href="./FILES.ar.md">العربية</a> · <a href="./FILES.ja.md">日本語</a> · <strong>Español</strong> · <a href="./FILES.pt-BR.md">Português (Brasil)</a></p>

# Guía de archivos · QuotaDesk

[Presentación](../README.es.md) · [Guía de uso](../User-Guide-1.9.1.es.md) · [Seguridad y privacidad](../SECURITY.es.md)

## Raíz

| Archivo | Función |
| --- | --- |
| [README.md](../README.md) | Presentación · 简体中文 |
| [README.en.md](../README.en.md) | Presentación · English |
| [README.ar.md](../README.ar.md) | Presentación · العربية |
| [README.ja.md](../README.ja.md) | Presentación · 日本語 |
| [README.es.md](../README.es.md) | Presentación · Español |
| [README.pt-BR.md](../README.pt-BR.md) | Presentación · Português (Brasil) |
| [使用说明-1.9.1.md](../使用说明-1.9.1.md) | Guía de uso · 简体中文 |
| [User-Guide-1.9.1.en.md](../User-Guide-1.9.1.en.md) | Guía de uso · English |
| [User-Guide-1.9.1.ar.md](../User-Guide-1.9.1.ar.md) | Guía de uso · العربية |
| [User-Guide-1.9.1.ja.md](../User-Guide-1.9.1.ja.md) | Guía de uso · 日本語 |
| [User-Guide-1.9.1.es.md](../User-Guide-1.9.1.es.md) | Guía de uso · Español |
| [User-Guide-1.9.1.pt-BR.md](../User-Guide-1.9.1.pt-BR.md) | Guía de uso · Português (Brasil) |
| [SECURITY.md](../SECURITY.md) | Seguridad y privacidad · 简体中文 |
| [SECURITY.en.md](../SECURITY.en.md) | Seguridad y privacidad · English |
| [SECURITY.ar.md](../SECURITY.ar.md) | Seguridad y privacidad · العربية |
| [SECURITY.ja.md](../SECURITY.ja.md) | Seguridad y privacidad · 日本語 |
| [SECURITY.es.md](../SECURITY.es.md) | Seguridad y privacidad · Español |
| [SECURITY.pt-BR.md](../SECURITY.pt-BR.md) | Seguridad y privacidad · Português (Brasil) |
| [LICENSE](../LICENSE) | Licencia MIT y derechos de autor |
| [.gitignore](../.gitignore) | Exclusión de datos privados y compilaciones |

## Ventana y controles

| Archivo | Función |
| --- | --- |
| [app/Desk.xaml](../app/Desk.xaml) | Diseño y estilos de la ventana WPF |
| [app/Desk.cs](../app/Desk.cs) | Inicio, cuentas y consultas |
| [app/Views.cs](../app/Views.cs) | Lista, tarjetas, filtros y detalles |
| [app/Sky.cs](../app/Sky.cs) | Recursos visuales e identificación de la ventana |

## Cuotas y suscripción

| Archivo | Función |
| --- | --- |
| [app/Bridge.cs](../app/Bridge.cs) | Verificación de la CLI y comunicación |
| [app/Quota.cs](../app/Quota.cs) | Lectura de cuotas y caché |
| [app/Diagnosis.cs](../app/Diagnosis.cs) | Diagnóstico de errores y estados |
| [app/Subscription.cs](../app/Subscription.cs) | Fechas de Plus y facturación |
| [app/Resets.cs](../app/Resets.cs) | Créditos de restablecimiento y caducidad |
| [app/LiveUsage.cs](../app/LiveUsage.cs) | Detección de eventos locales de uso |
| [app/LivePanel.cs](../app/LivePanel.cs) | Aplicación de eventos al panel |
| [app/RefreshSettings.cs](../app/RefreshSettings.cs) | Intervalos y actualización tras el cambio |

## Cuentas e historial

| Archivo | Función |
| --- | --- |
| [app/Desktop.cs](../app/Desktop.cs) | Verificación del proceso y de la hora de inicio |
| [app/Switch.cs](../app/Switch.cs) | Cambio de cuenta y recuperación |
| [app/WindowsHost.cs](../app/WindowsHost.cs) | Detección e inicio del cliente de Windows |
| [app/AutoClose.cs](../app/AutoClose.cs) | Comprobación previa al cierre forzado |
| [app/SharedHistory.cs](../app/SharedHistory.cs) | Gestión de uniones del historial |

## Compilación y recursos

| Archivo | Función |
| --- | --- |
| [app/build.ps1](../app/build.ps1) | Compilación e inclusión de recursos |
| [app/MakeIcon.cs](../app/MakeIcon.cs) | Generación de iconos de varios tamaños |
| [app/QuotaDesk.png](../app/QuotaDesk.png) | Imagen original del icono |
| [app/Icons.svg](../app/Icons.svg) | Iconos de acciones y estados |
| [app/Lake.png](../app/Lake.png) | Fondo del lago |
| [app/Balloon.png](../app/Balloon.png) | Ilustración del globo |

## Pruebas

| Archivo | Función |
| --- | --- |
| [qa/check.ps1](../qa/check.ps1) | Compilación y ejecución de pruebas |
| [qa/test.cs](../qa/test.cs) | Cuotas, caché y diagnóstico |
| [qa/uitests.cs](../qa/uitests.cs) | Interfaz, eventos y temporizador |
| [qa/switchtests.cs](../qa/switchtests.cs) | Simulación de cambios y recuperación |
| [qa/closetests.cs](../qa/closetests.cs) | Pruebas del cierre de procesos |
| [qa/historytests.cs](../qa/historytests.cs) | Verificación de uniones de directorios |

## Guías y capturas

| Archivo | Función |
| --- | --- |
| [docs/FILES.md](../docs/FILES.md) | Guía de archivos · 简体中文 |
| [docs/FILES.en.md](../docs/FILES.en.md) | Guía de archivos · English |
| [docs/FILES.ar.md](../docs/FILES.ar.md) | Guía de archivos · العربية |
| [docs/FILES.ja.md](../docs/FILES.ja.md) | Guía de archivos · 日本語 |
| [docs/FILES.es.md](../docs/FILES.es.md) | Guía de archivos · Español |
| [docs/FILES.pt-BR.md](../docs/FILES.pt-BR.md) | Guía de archivos · Português (Brasil) |
| [docs/overview.png](../docs/overview.png) | Ejemplo de lista de cuentas |
| [docs/cards.png](../docs/cards.png) | Ejemplo de tarjetas |
| [docs/detail.png](../docs/detail.png) | Ejemplo de detalles de cuenta |
