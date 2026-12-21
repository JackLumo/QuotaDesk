<p align="center"><img src="../../app/QuotaDesk.png" width="76" alt="QuotaDesk"></p>

<h1 align="center">QuotaDesk</h1>

<p align="center" dir="ltr"><a href="../../README.md">简体中文</a> · <a href="../en/README.md">English</a> · <a href="../ar/README.md">العربية</a> · <a href="../ja/README.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/README.md">Português (Brasil)</a></p>

<p align="center" dir="ltr"><a href="https://github.com/JackLumo/QuotaDesk">JackLumo/QuotaDesk</a> · Codex quota manager for Windows · <a href="../../LICENSE">MIT + Commons Clause 1.0</a></p>

Gestor de cuotas de Codex para Windows. Consulta el saldo de varias cuentas en ventanas de 5 horas y 7 días, la hora de cada reinicio, las fechas de Plus y los créditos de restablecimiento.

**[Descargar para Windows · 1.10.0 (ZIP)](https://github.com/JackLumo/QuotaDesk/releases/download/v1.10.0/QuotaDesk-1.10.0-Windows.zip)** · [SHA-256](https://github.com/JackLumo/QuotaDesk/releases/tag/v1.10.0)

[Guía de uso](./GUIDE.md) · [Seguridad y privacidad](./SECURITY.md) · [Guía de archivos](./FILES.md) · [Contacto](#contacto-y-comentarios)

Necesitas Codex de Microsoft Store, la CLI de Codex con firma oficial y .NET Framework 4.8. Compartir el historial requiere NTFS. La interfaz está en chino simplificado. La guía incluye los nombres de los botones y su función en español. Proyecto comunitario independiente de OpenAI.

**El ejecutable no tiene firma digital.** Comprueba el SHA-256 del ZIP en la página de la versión. Cierra cualquier versión anterior de QuotaDesk, descomprime el archivo y ejecuta `QuotaDesk-1.10.0.exe`. Pulsa **添加账号** para autorizar tu cuenta en el sitio oficial.

> **Guarda el trabajo y espera a que terminen las tareas.** Si se solicita, pulsa Ctrl+Q en ChatGPT o sal desde la bandeja del sistema. Si se agota el tiempo, se cancela el cambio. Continuar un chat puede enviar el contexto anterior con la nueva cuenta. Usa solo cuentas que puedan compartir el historial.

La sincronización local viene activada y actualiza la cuenta identificada sin tráfico adicional. La actualización automática por internet está desactivada inicialmente. Al añadir una cuenta o cambiar a ella correctamente, se consulta esa cuenta una vez.

![Lista de cuentas con cuotas y horarios de ejemplo](../overview.png)

[Vista de tarjetas](../cards.png) · [Detalles de la cuenta](../detail.png)

**Novedades de 1.10.0**　El cambio de cuenta conserva los proyectos y las sesiones locales sin crear proyectos ni copiar chats. Busca en el historial comprimido con **本机任务** y selecciona varias cuentas en [Token 统计](../token-usage.png) para estimar el coste de la API en dólares. [Actualizar o desinstalar](./GUIDE.md#actualizar-o-desinstalar)

## Compilación y pruebas

En la raíz del repositorio, ejecuta estos comandos en Windows PowerShell. El resultado se guarda en `app\QuotaDesk（额度管家）.exe`. Las pruebas usan perfiles simulados y no cubren el cambio completo entre cuentas reales.

La compilación comprueba los paquetes de NuGet con SHA-256 e integra las bibliotecas en el EXE. **QuotaDesk-1.10.0-source.zip** incluye los paquetes para compilar sin conexión.

```powershell
powershell.exe -NoProfile -File .\app\build.ps1
powershell.exe -NoProfile -File .\qa\check.ps1
```

## Contacto y comentarios

- **Licencias comerciales y colaboraciones** Contacta con el responsable del proyecto en [Telegram · @YingYingUu](https://t.me/YingYingUu).
- **Errores y sugerencias** [Abre un informe en GitHub](https://github.com/JackLumo/QuotaDesk/issues/new). Para los errores, incluye los pasos para reproducirlos y las versiones de Windows, Codex y QuotaDesk.
- **Seguridad** Sigue la [política de seguridad](./SECURITY.md). No publiques correos electrónicos, credenciales, registros completos ni conversaciones.

## Licencia y uso comercial

**[MIT + Commons Clause 1.0](../../LICENSE)**

Se permiten sin coste el uso personal, el estudio, la investigación, las modificaciones y el uso interno de las empresas. Conserva los avisos de autoría, la licencia MIT y la condición Commons Clause al redistribuir.

La reventa directa, la venta de copias con cambios meramente estéticos y la oferta a terceros a cambio de una contraprestación de productos o servicios cuyo valor derive total o sustancialmente de las funciones del programa requieren autorización adicional. [Contacta con el responsable del proyecto](#contacto-y-comentarios) para obtener una licencia comercial.

La condición se aplica desde el cambio que la introdujo. Las versiones anteriores bajo MIT conservan su licencia, incluida [v1.9.1](https://github.com/JackLumo/QuotaDesk/blob/v1.9.1/LICENSE).
