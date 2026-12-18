# Seguridad y privacidad

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <a href="../en/SECURITY.md">English</a> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/SECURITY.md">Português (Brasil)</a></p>

[QuotaDesk](./README.md) · [Guía de uso](./GUIDE.md) · [Guía de archivos](./FILES.md)

La versión 1.9.2 comprueba las sesiones antes de reiniciar. Tras verificar la ruta, el nombre y el ID, corrige la ruta en el índice compartido sin cambiar los chats. La sincronización local puede recuperar eventos de los últimos 90 segundos y corregir el reinicio provisional si la otra ventana identifica una sola cuenta. Si ambos períodos empiezan juntos, se comprueban la hora de inicio, la consulta y los posibles conflictos entre cuentas.

## Autorización y almacenamiento

La autorización se realiza en el sitio oficial mediante la CLI de Codex y el almacén de credenciales de Windows. No compartas contraseñas, códigos, secretos de segundo factor ni claves de recuperación. Las cuotas se consultan mediante la CLI. Para obtener las fechas de Plus se usa un token en memoria en solicitudes HTTPS de solo lectura a `chatgpt.com`.

El correo, los identificadores y los resultados se cifran para el usuario actual de Windows. Otros programas que se ejecuten con la misma identidad podrían acceder a ellos. Al copiar un correo oculto, la dirección completa puede quedar en el historial del portapapeles.

## Sincronización e historial

La sincronización local está activa inicialmente. Lee hasta los últimos 128 KiB de archivos de sesión modificados. Pueden incluir fragmentos de chat. Esta función filtra los eventos de uso en memoria sin guardar, registrar ni transmitir el texto. La coincidencia de ventana, plan y hora de reinicio no acredita la identidad. El temporizador de red está desactivado inicialmente. Añadir o cambiar de cuenta correctamente inicia una consulta.

Las uniones de directorios y el índice compartido permiten acceder a conversaciones originales. Borrar o archivar puede afectarlas. Continuar un chat puede enviar contexto desde otra cuenta. Evita compartir entre ámbitos confidenciales distintos. No subas ni borres de forma recursiva estas carpetas. Usa **断开本机历史目录联接** para desconectar las uniones.

- `%LOCALAPPDATA%\QuotaDesk`
- `%USERPROFILE%\.codex`

Usa el canal privado de GitHub para informar de vulnerabilidades. Si no está disponible, pide una vía privada sin revelar detalles sensibles.
