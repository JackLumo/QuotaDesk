# Seguridad y privacidad

<p align="center" dir="ltr"><a href="../../SECURITY.md">简体中文</a> · <a href="../en/SECURITY.md">English</a> · <a href="../ar/SECURITY.md">العربية</a> · <a href="../ja/SECURITY.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/SECURITY.md">Português (Brasil)</a></p>

[QuotaDesk](./README.md) · [Guía de uso](./GUIDE.md) · [Guía de archivos](./FILES.md)

Guarda tu trabajo y espera a que terminen las tareas. QuotaDesk solicita el cierre normal de Codex. Pasados seis segundos, puede volver a comprobar la identidad del proceso principal y forzar su cierre. Podrías perder cambios sin guardar. Puedes cancelar durante la espera.

Las estadísticas leen bajo demanda las sesiones locales normales y comprimidas con Zstandard sin consultar la facturación. La caché protegida por DPAPI de Windows guarda hasta 160 ciclos de cuota por cuenta para estimar el consumo. El visor de solo lectura puede mostrar mensajes y respuestas privados de otras cuentas del mismo usuario de Windows.

El cambio de cuenta deja intactos los proyectos, las conversaciones, las vistas previas, los elementos fijados y el panel lateral. Conserva los enlaces existentes. Cada perfil sin enlaces mantiene su propio historial. Se ignora la antigua opción keep-projects.txt.

**••• → 仅从列表移除** quita la fila y su caché de cuota incluso sin conexión y conserva la autorización. **退出并移除** también solicita cerrar la sesión mediante la CLI oficial tras verificar la identidad. Ambas acciones conservan los proyectos y las conversaciones.

Elige **仅卸载此 EXE…** en el menú de la bandeja o del logotipo y verifica la ruta. Al salir solo se elimina ese EXE. Las demás copias, descargas, accesos directos, cuentas y conversaciones permanecen.

Para versiones anteriores, cierra QuotaDesk y elimina solo el EXE antiguo. Nunca borres de forma recursiva %LOCALAPPDATA%\QuotaDesk ni %USERPROFILE%\.codex. Los enlaces pueden apuntar a conversaciones originales. Se conservan las credenciales de Windows.

## Autorización y almacenamiento

La autorización se realiza en el sitio oficial mediante la CLI de Codex y el almacén de credenciales de Windows. No compartas contraseñas, códigos, secretos de segundo factor ni claves de recuperación. Las cuotas se consultan mediante la CLI. Para obtener las fechas de Plus se usa un token en memoria en solicitudes HTTPS de solo lectura a `chatgpt.com`.

El correo, los identificadores y los resultados se cifran para el usuario actual de Windows. Otros programas que se ejecuten con la misma identidad podrían acceder a ellos. Al copiar un correo oculto, la dirección completa puede quedar en el historial del portapapeles.

## Sincronización e historial

Los eventos locales no identifican la cuenta de forma fiable. Se comprueban la ventana, el plan y las horas de reinicio. Se descartan las coincidencias ambiguas. Por cada archivo modificado se lee hasta 1 MiB del final en cada pasada. Puede incluir texto del chat. La función filtra los eventos en memoria sin guardar, registrar ni transmitir mensajes. Los cambios de cuota y la hora local se guardan en una caché cifrada para el usuario de Windows.

Las uniones de directorios y el índice compartido permiten acceder a conversaciones originales. Borrar o archivar puede afectarlas. Continuar un chat puede enviar contexto desde otra cuenta. Evita compartir entre ámbitos confidenciales distintos. No subas ni borres de forma recursiva estas carpetas. Usa **断开本机历史目录联接** para desconectar las uniones.

- `%LOCALAPPDATA%\QuotaDesk`
- `%USERPROFILE%\.codex`

Usa el canal privado de GitHub para informar de vulnerabilidades. Si no está disponible, pide una vía privada sin revelar detalles sensibles.
