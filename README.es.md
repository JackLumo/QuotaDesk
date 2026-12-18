<p align="center"><img src="./app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk</h1>

<p align="center" dir="ltr"><a href="./README.md">简体中文</a> · <a href="./README.en.md">English</a> · <a href="./README.ar.md">العربية</a> · <a href="./README.ja.md">日本語</a> · <strong>Español</strong> · <a href="./README.pt-BR.md">Português (Brasil)</a></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · MIT</p>

Gestor de cuotas de Codex para Windows. Consulta el saldo de varias cuentas en ventanas de 5 horas y 7 días, la hora de cada reinicio, las fechas de Plus y los créditos de restablecimiento.

**[Descargar para Windows · 1.9.1 (ZIP)](https://github.com/JackLumo/QuotaDesk/releases/download/v1.9.1/QuotaDesk-1.9.1-Windows.zip)** · [SHA-256](https://github.com/JackLumo/QuotaDesk/releases/tag/v1.9.1)

[Guía de uso](./User-Guide-1.9.1.es.md) · [Seguridad y privacidad](./SECURITY.es.md) · [Guía de archivos](./docs/FILES.es.md)

Necesitas Codex de Microsoft Store, la CLI de Codex con firma oficial y .NET Framework 4.8. Compartir el historial requiere NTFS. La interfaz está en chino simplificado. La guía incluye los nombres de los botones y su función en español. Proyecto comunitario independiente de OpenAI.

**El ejecutable no tiene firma digital.** Comprueba el SHA-256 del ZIP en la página de la versión. Cierra cualquier versión anterior de QuotaDesk, descomprime el archivo y ejecuta `QuotaDesk（额度管家）.exe`. Pulsa **添加账号** para autorizar tu cuenta en el sitio oficial.

> **Guarda tu trabajo antes de cambiar de cuenta.** 切换并重启 cierra y vuelve a abrir Codex sin pedir confirmación. Puede forzar el cierre. Continuar una conversación puede enviar el contexto anterior desde la nueva cuenta. Usa esta función solo si las cuentas pueden compartir el historial.

La sincronización local viene activada y actualiza la cuenta identificada sin tráfico adicional. La actualización automática por internet está desactivada inicialmente. Al añadir una cuenta o cambiar a ella correctamente, se consulta esa cuenta una vez.

![Lista de cuentas con cuotas y horarios de ejemplo](./docs/overview.png)

[Vista de tarjetas](./docs/cards.png) · [Detalles de la cuenta](./docs/detail.png)

## Compilación y pruebas

En la raíz del repositorio, ejecuta estos comandos en Windows PowerShell. El resultado se guarda en `app\QuotaDesk（额度管家）.exe`. Las pruebas usan perfiles simulados y no cubren el cambio completo entre cuentas reales.

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
powershell.exe -NoProfile -File .\qa\check.ps1
```

[Informar de un problema](https://github.com/JackLumo/QuotaDesk/issues/new) · [MIT](./LICENSE)

Omite direcciones, credenciales, registros y chats. Al redistribuir el programa, conserva el aviso de derechos de autor y la licencia.
