# Seguridad y privacidad

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <a href="../en/SECURITY.md">English</a> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/SECURITY.md">Português (Brasil)</a></p>

[QuotaDesk](./README.md) · [Guía de uso](./GUIDE.md) · [Guía de archivos](./FILES.md)

Guarda el trabajo y espera a que terminen las tareas antes de cambiar de cuenta. La versión 1.10.0 reutiliza las sesiones locales y consulta el índice en modo de solo lectura. Conserva los archivos, las vistas previas, las rutas, la pertenencia a proyectos y los chats fijados.

Las estadísticas leen bajo demanda las sesiones locales normales y comprimidas con Zstandard sin consultar la facturación. La caché protegida por DPAPI de Windows guarda hasta 160 ciclos de cuota por cuenta para estimar el consumo. El visor de solo lectura puede mostrar mensajes y respuestas privados de otras cuentas del mismo usuario de Windows.

La comprobación de proyectos está activada de forma predeterminada y se configura en `%LOCALAPPDATA%\QuotaDesk\keep-projects.txt`. Con Codex cerrado, se completan las entradas, el orden, las correspondencias de ID y las asignaciones del perfil de destino. Antes de escribir, Windows protege los valores anteriores de los campos modificados para el usuario actual y los guarda en `quotadesk-projects.bak` en ese perfil. Úsalo solo si puedes compartir nombres, rutas y títulos de chats. Los permisos no cambian. Los proyectos remotos y en la nube permanecen separados.

Utiliza esta función solo entre cuentas que puedan compartir el historial. Las uniones de directorios se conservan al cambiar de cuenta. Si aún hay tareas que dependen de ellas, la aplicación marca el perfil como retirado en su carpeta original al eliminar la cuenta. Conserva esa carpeta para poder abrir las tareas.

## Autorización y almacenamiento

La autorización se realiza en el sitio oficial mediante la CLI de Codex y el almacén de credenciales de Windows. No compartas contraseñas, códigos, secretos de segundo factor ni claves de recuperación. Las cuotas se consultan mediante la CLI. Para obtener las fechas de Plus se usa un token en memoria en solicitudes HTTPS de solo lectura a `chatgpt.com`.

El correo, los identificadores y los resultados se cifran para el usuario actual de Windows. Otros programas que se ejecuten con la misma identidad podrían acceder a ellos. Al copiar un correo oculto, la dirección completa puede quedar en el historial del portapapeles.

## Sincronización e historial

Los eventos locales no identifican la cuenta de forma fiable. Se comprueban la ventana, el plan y las horas de reinicio. Se descartan las coincidencias ambiguas. Por cada archivo modificado se lee hasta 1 MiB del final en cada pasada. Puede incluir texto del chat. La función filtra los eventos en memoria sin guardar, registrar ni transmitir mensajes. Los cambios de cuota y la hora local se guardan en una caché cifrada para el usuario de Windows.

Las uniones de directorios y el índice compartido permiten acceder a conversaciones originales. Borrar o archivar puede afectarlas. Continuar un chat puede enviar contexto desde otra cuenta. Evita compartir entre ámbitos confidenciales distintos. No subas ni borres de forma recursiva estas carpetas. Usa **断开本机历史目录联接** para desconectar las uniones.

- `%LOCALAPPDATA%\QuotaDesk`
- `%USERPROFILE%\.codex`

Usa el canal privado de GitHub para informar de vulnerabilidades. Si no está disponible, pide una vía privada sin revelar detalles sensibles.
