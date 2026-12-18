# Seguridad y privacidad

<p align="center" dir="ltr"><a href="./SECURITY.md">简体中文</a> · <a href="./SECURITY.en.md">English</a> · <a href="./SECURITY.ar.md">العربية</a> · <a href="./SECURITY.ja.md">日本語</a> · <strong>Español</strong> · <a href="./SECURITY.pt-BR.md">Português (Brasil)</a></p>

[QuotaDesk](./README.es.md) · [Guía de uso](./User-Guide-1.9.1.es.md) · [Guía de archivos](./docs/FILES.es.md)

## Autorización y almacenamiento

La autorización se realiza en el sitio oficial mediante la CLI de Codex y el almacén de credenciales de Windows. No compartas contraseñas, códigos, secretos de segundo factor ni claves de recuperación. Las cuotas se consultan mediante la CLI. Para obtener las fechas de Plus se usa un token en memoria en solicitudes HTTPS de solo lectura a `chatgpt.com`.

El correo, los identificadores y los resultados se cifran para el usuario actual de Windows. Otros programas que se ejecuten con la misma identidad podrían acceder a ellos. Al copiar un correo oculto, la dirección completa puede quedar en el historial del portapapeles.

## Sincronización e historial

La sincronización local está activa inicialmente. Lee hasta los últimos 128 KiB de archivos de sesión modificados. Pueden incluir fragmentos de chat. Esta función filtra los eventos de uso en memoria sin guardar, registrar ni transmitir el texto. La coincidencia de ventana, plan y hora de reinicio no acredita la identidad. El temporizador de red está desactivado inicialmente. Añadir o cambiar de cuenta correctamente inicia una consulta.

Las uniones de directorios y el índice compartido permiten acceder a conversaciones originales. Borrar o archivar puede afectarlas. Continuar un chat puede enviar contexto desde otra cuenta. Evita compartir entre ámbitos confidenciales distintos. No subas ni borres de forma recursiva estas carpetas. Usa **断开本机历史目录联接** para desconectar las uniones.

- `%LOCALAPPDATA%\QuotaDesk`
- `%USERPROFILE%\.codex`

Usa el canal privado de GitHub para informar de vulnerabilidades. Si no está disponible, pide una vía privada sin revelar detalles sensibles.
