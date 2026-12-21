# QuotaDesk 1.10.0 · Guía de uso

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <a href="../en/GUIDE.md">English</a> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/GUIDE.md">Português (Brasil)</a></p>

[QuotaDesk](./README.md) · [Seguridad y privacidad](./SECURITY.md) · [Guía de archivos](./FILES.md)

Guarda el trabajo y espera a que terminen las tareas antes de cambiar de cuenta. La versión 1.10.0 reutiliza las sesiones locales y consulta el índice en modo de solo lectura. Conserva los archivos, las vistas previas, las rutas, la pertenencia a proyectos y los chats fijados.

## Proyectos locales y chats recientes tras cambiar de cuenta

Cada perfil guarda su propia barra lateral. La opción **本机任务 → 切换时补齐已有本机项目的侧栏记录** está activa de forma predeterminada. Con Codex cerrado, QuotaDesk consulta los proyectos locales registrados en el índice compartido y añade solo las entradas de visualización que faltan en el perfil de destino. Respeta los nombres y el orden existentes.

Desactiva la opción para dejar intactos los ajustes de la barra lateral. Se conservan los grupos y las fijaciones anteriores. Puedes quitar en Codex las que haya añadido una versión anterior. El cambio no abre chats ni envía mensajes.

Codex controla la visibilidad. Comprueba los grupos contraídos y los filtros de cuenta. Se omiten los proyectos remotos, en la nube, pendientes de eliminación, sin carpeta o con conflictos. Cambiar de cuenta no recupera archivos ausentes ni tareas sin guardar.

## Actualizar o desinstalar

Para actualizar, cierra QuotaDesk, sustituye el EXE y conserva `%LOCALAPPDATA%\QuotaDesk`. No hace falta editar el Registro.

Para quitar los perfiles, guarda tu trabajo, cierra Codex y selecciona **••• → 退出并移除** en cada cuenta. Pueden quedar carpetas `removed-…`. Cierra QuotaDesk y elimina el programa. Borra los datos restantes solo después de comprobar que no quedan archivos de trabajo, uniones de directorios ni enlaces simbólicos. Si hay errores, detente. Conserva `%USERPROFILE%\.codex`, los archivos de sesión enlazados y las demás credenciales de Windows.

Utiliza esta función solo entre cuentas que puedan compartir el historial. Las uniones de directorios se conservan al cambiar de cuenta. Si aún hay tareas que dependen de ellas, la aplicación marca el perfil como retirado en su carpeta original al eliminar la cuenta. Conserva esa carpeta para poder abrir las tareas.

## Historial local y consumo de tokens

Busca por título o proyecto en **本机任务**. Activa **含归档** para incluir los chats archivados. El filtro de cuenta de Codex puede ocultar chats en la barra lateral. **只读查看** muestra el texto en caché, que puede estar incompleto. **在 Codex 打开** envía el identificador original a Codex, que decide si puedes continuar. **复制排查结果** copia solo la versión, el estado y las cantidades.

En **Token 统计**, pulsa **清空选择** y marca las cuentas. **本机全部** incluye el uso sin atribuir y **全选账号** lo excluye. **分模型查看** agrupa por modelo para el periodo elegido. La asignación por ciclos de cuota es aproximada. Agrupar por creador atribuye todo el chat a la cuenta original. La estimación en USD usa las [tarifas estándar de texto](https://developers.openai.com/api/docs/pricing) de entrada, caché y salida. El importe facturado puede variar.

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

La sincronización local viene activada. Cuando Codex registra un consumo que se puede asociar a la cuenta actual, la lista, las tarjetas y los detalles abiertos muestran los saldos y los reinicios de 5 horas y 7 días. El saldo de 5 horas puede bajar aunque el semanal siga al 100 %. El resto de cuentas, las suscripciones y los créditos requieren consultas en línea.

La sincronización local no envía solicitudes de red. Vigila los cambios, revisa archivos recientes cada 12 segundos y sesiones antiguas activas aproximadamente cada minuto. Al iniciarse, lee la caché cifrada y comprueba eventos vigentes de la ventana actual de hasta 6 horas de antigüedad. Conserva los valores si faltan datos o hay dudas.

## Cambiar de cuenta

Guarda tu trabajo y pulsa **切换并重启**. La CLI comprueba la cuenta. Después de verificar el proceso y la ventana activa, QuotaDesk solicita el cierre con Ctrl+Q. Si hace falta, sal desde la bandeja del sistema. Puedes cancelar la espera. Si no se confirma la salida en un minuto, se detiene el cambio. Comprueba el correo y el espacio de trabajo tras reiniciar. Para recuperar el perfil predeterminado, cierra Codex por completo y ábrelo desde Inicio.

## Interpretar estados y fechas

**额度可查** significa que se obtuvo la cuota. **普通用量可用** confirma el uso ordinario. Ante **用量受限**, revisa el próximo reinicio y el límite de gasto. Con **需登录** o **续期冲突**, actualiza la fila y vuelve a autorizar si es necesario. Un error 401 o 403 por sí solo no confirma una suspensión. Para **账号已停用**, **已暂停** o **已删除**, consulta las notificaciones oficiales. Si falla la red, inténtalo más tarde.

**有重置卡** filtra los créditos de restablecimiento disponibles. Cero indica que no quedan. Un guion indica un dato desconocido. QuotaDesk no los consume. El fin del periodo de Plus puede diferir de la renovación y de la próxima factura. Confirma los cargos con tu proveedor.
