# QuotaDesk 1.9.5 · Guía de uso

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <a href="../en/GUIDE.md">English</a> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/GUIDE.md">Português (Brasil)</a></p>

[QuotaDesk](./README.md) · [Seguridad y privacidad](./SECURITY.md) · [Guía de archivos](./FILES.md)

La versión 1.9.5 verifica los ID y los archivos de las tareas recientes. Corrige rutas verificadas y completa vistas previas vacías en el índice compartido sin cambiar las conversaciones, su titular ni sus proyectos. La sincronización local puede recuperar eventos de los últimos 90 segundos.

## Proyectos locales y chats recientes tras cambiar de cuenta

Guarda el trabajo y pulsa **切换并重启**. Al cerrarse la ventana anterior, QuotaDesk comprueba las tareas recién guardadas y completa la lista de proyectos y las asignaciones con los identificadores verificados del índice compartido. Respeta los nombres, el orden, las secciones y los chats fijados a mano. Distingue los proyectos que usan una misma carpeta.

Despliega el proyecto original en la barra lateral de Codex. Las versiones compatibles fijan el último chat independiente. QuotaDesk solo retira el anclaje automático anterior si no ha cambiado de posición. Si lo quitas a mano, se respeta tu decisión en el siguiente cambio. No se abre ni se envía ninguna conversación automáticamente.

Las dos opciones al pie de **本机任务** están activadas de forma predeterminada y surten efecto en el siguiente cambio. El panel agrupa por proyecto las últimas 32 tareas sin archivar. La verificación cubre los registros locales. Los filtros, las secciones plegadas, los archivos sin guardar y los errores de visualización pueden ocultar tareas. Se omiten los proyectos en la nube, remotos, pendientes de eliminación, sin carpeta o con conflictos.

## Actualizar o desinstalar

Para actualizar, cierra QuotaDesk, sustituye el EXE y conserva `%LOCALAPPDATA%\QuotaDesk`. No hace falta editar el Registro.

Para quitar los perfiles, guarda tu trabajo, cierra Codex y selecciona **••• → 退出并移除** en cada cuenta. Pueden quedar carpetas `removed-…`. Cierra QuotaDesk y elimina el programa. Borra los datos restantes solo después de comprobar que no quedan archivos de trabajo, uniones de directorios ni enlaces simbólicos. Si hay errores, detente. Conserva `%USERPROFILE%\.codex`, los archivos de sesión enlazados y las demás credenciales de Windows.

**本机任务** muestra hasta 32 tareas locales, incluso títulos de otras cuentas. El filtro de cuenta puede ocultar tareas. Usa **在 Codex 打开** únicamente si puedes compartir el historial. **复制排查结果** copia solo la versión, el estado y las cantidades.

## Primeros pasos

Cierra la copia anterior de QuotaDesk y ejecuta el programa descomprimido. No requiere permisos de administrador. Normalmente conserva los perfiles y resultados anteriores. **添加账号** abre la autorización oficial. **连续授权** permite autorizar varias cuentas una a una. Para volver a iniciar sesión, elige **重新授权** en el menú de la fila.

## Leer el panel

- Pulsa el avatar, el correo, el nombre o **账号详情** para abrir los detalles. Pulsa una barra o una hora para resaltar la ventana de 5 horas o 7 días. Los horarios se muestran en la zona de Windows. La ficha incluye el año. Pulsa Esc para salir.
- El monitor verde **当前窗口** indica una coincidencia con la ventana local. Confirma la identidad en Codex. **低额度** filtra las cuentas disponibles con un 20 % o menos en alguna ventana.
- Usa Ctrl + K para buscar por correo, número, plan o espacio de trabajo. **全部账号** borra los filtros. El selector junto al buscador cambia entre lista y tarjetas. Pulsa una cabecera para ordenar.

## Actualizar datos

| Control | Comportamiento |
| --- | --- |
| 本地同步 | Activo de forma predeterminada. Lee eventos locales sin tráfico adicional y actualiza solo las cuotas y horas de la ventana identificada. Pasa el cursor sobre 等待 para conocer el motivo de la espera. |
| 刷新筛选结果 / 刷新全部 | Consulta en línea las filas filtradas o todas las cuentas. También puedes actualizar una fila. Se comprueban hasta seis cuotas en paralelo y las fechas de Plus se consultan por separado. |
| 自动刷新 | Desactivado al instalar. Elige 1, 5, 10, 20, 30 o 60 minutos. Espera un intervalo y consulta todas las cuentas, incluso las ocultas. Omite la ronda durante una consulta, un cambio de cuenta o mientras se muestran los detalles. |

Al abrir, se cargan los datos guardados. Tras añadir una cuenta o cambiar a ella correctamente, se consulta una vez. Un cambio correcto o una actualización completa reinician el temporizador. Cancelar no detiene las solicitudes ya enviadas.

## Cambiar de cuenta

Guarda tu trabajo y pulsa **切换并重启**. La CLI comprueba la identidad de destino. Si Codex no se cierra en tres segundos, QuotaDesk puede forzar el cierre tras verificar de nuevo el proceso. Si no puede confirmar la salida, cancela el cambio. Al reiniciar, comprueba el correo y el espacio de trabajo. Para recuperar el perfil predeterminado, cierra Codex por completo y ábrelo desde Inicio.

## Interpretar estados y fechas

**额度可查** significa que se obtuvo la cuota. **普通用量可用** confirma el uso ordinario. Ante **用量受限**, revisa el próximo reinicio y el límite de gasto. Con **需登录** o **续期冲突**, actualiza la fila y vuelve a autorizar si es necesario. Un error 401 o 403 por sí solo no confirma una suspensión. Para **账号已停用**, **已暂停** o **已删除**, consulta las notificaciones oficiales. Si falla la red, inténtalo más tarde.

**有重置卡** filtra los créditos de restablecimiento disponibles. Cero indica que no quedan. Un guion indica un dato desconocido. QuotaDesk no los consume. El fin del periodo de Plus puede diferir de la renovación y de la próxima factura. Confirma los cargos con tu proveedor.
