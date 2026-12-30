# QuotaDesk 1.11.1 · Guía de uso

<p align="center" dir="ltr"><a href="../zh-CN/GUIDE.md">简体中文</a> · <a href="../en/GUIDE.md">English</a> · <a href="../ar/GUIDE.md">العربية</a> · <a href="../ja/GUIDE.md">日本語</a> · <strong>Español</strong> · <a href="../pt-BR/GUIDE.md">Português (Brasil)</a></p>

[QuotaDesk](./README.md) · [Seguridad y privacidad](./SECURITY.md) · [Guía de archivos](./FILES.md)

Guarda tu trabajo. El cambio reinicia Codex con el perfil local seleccionado sin esperar a que terminen las tareas o las consultas de cuota. Tras dos segundos, QuotaDesk puede verificar de nuevo el proceso principal y forzar su cierre. Podrías perder cambios sin guardar.

## Proyectos locales y chats recientes tras cambiar de cuenta

El cambio de cuenta deja intactos los proyectos, las conversaciones, las vistas previas, los elementos fijados y el panel lateral. Conserva los enlaces existentes. Cada perfil sin enlaces mantiene su propio historial. Se ignora la antigua opción keep-projects.txt.

En un perfil independiente, usa **本机任务** o **Token 统计** para consultar su historial o el predeterminado (**默认历史**). Solo cambia la vista. Codex puede filtrar el panel por cuenta o espacio de trabajo.

La **X** oculta QuotaDesk en la bandeja. Pulsa el icono o vuelve a ejecutar el EXE para restaurar la ventana. Para salir, haz clic derecho en el icono o pulsa el logotipo superior izquierdo y elige **退出额度管家**.

**••• → 仅从列表移除** quita la fila y su caché de cuota incluso sin conexión y conserva la autorización. **退出并移除** también solicita cerrar la sesión mediante la CLI oficial tras verificar la identidad. Ambas acciones conservan los proyectos y las conversaciones.

## Actualizar o desinstalar

Para actualizar, cierra QuotaDesk, sustituye el EXE y conserva `%LOCALAPPDATA%\QuotaDesk`. No hace falta editar el Registro.

Elige **仅卸载此 EXE…** en el menú de la bandeja o del logotipo y verifica la ruta. Al salir solo se elimina ese EXE. Las demás copias, descargas, accesos directos, cuentas y conversaciones permanecen.

Para versiones anteriores, cierra QuotaDesk y elimina solo el EXE antiguo. Nunca borres de forma recursiva %LOCALAPPDATA%\QuotaDesk ni %USERPROFILE%\.codex. Los enlaces pueden apuntar a conversaciones originales. Se conservan las credenciales de Windows.

Comprueba la cuenta de destino y, al reiniciarse Codex, verifica el correo y el espacio de trabajo.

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
| 刷新筛选结果 / 刷新全部 | Consulta en línea las filas filtradas o todas las cuentas. También puedes actualizar una fila. Se comprueban hasta tres cuotas en paralelo y las fechas de Plus se consultan por separado. |
| 自动刷新 | Desactivado al instalar. Elige 1, 5, 10, 20, 30 o 60 minutos. Espera un intervalo y consulta todas las cuentas, incluso las ocultas. Omite la ronda durante una consulta, un cambio de cuenta o mientras se muestran los detalles. |

Al añadir una cuenta se consulta una vez. El cambio interrumpe la actualización en curso y no inicia otra. Una actualización completa o un cambio correcto reinicia el temporizador.

Las actualizaciones manuales y programadas se reintentan una vez si se agota el tiempo. Si existe un resultado anterior para la misma cuenta, se muestra su hora. Actualiza una sola fila para consultar las fechas de caducidad de las tarjetas de reinicio.

La sincronización local viene activada. Cuando Codex registra un consumo que se puede asociar a la cuenta actual, la lista, las tarjetas y los detalles abiertos muestran los saldos y los reinicios de 5 horas y 7 días. El saldo de 5 horas puede bajar aunque el semanal siga al 100 %. El resto de cuentas, las suscripciones y los créditos requieren consultas en línea.

La sincronización local no envía solicitudes de red. Vigila los cambios, revisa archivos recientes cada 12 segundos y sesiones antiguas activas aproximadamente cada minuto. Al iniciarse, lee la caché cifrada y comprueba eventos vigentes de la ventana actual de hasta 6 horas de antigüedad. Conserva los valores si faltan datos o hay dudas.

## Cambiar de cuenta

**切换并重启**　Guarda tu trabajo. El cambio reinicia Codex con el perfil local seleccionado sin esperar a que terminen las tareas o las consultas de cuota. Tras dos segundos, QuotaDesk puede verificar de nuevo el proceso principal y forzar su cierre. Podrías perder cambios sin guardar.

## Interpretar estados y fechas

**额度可查** significa que se obtuvo la cuota. **普通用量可用** confirma el uso ordinario. Ante **用量受限**, revisa el próximo reinicio y el límite de gasto. Con **需登录** o **续期冲突**, actualiza la fila y vuelve a autorizar si es necesario. Un error 401 o 403 por sí solo no confirma una suspensión. Para **账号已停用**, **已暂停** o **已删除**, consulta las notificaciones oficiales. Si falla la red, inténtalo más tarde.

**有重置卡** filtra los créditos de restablecimiento disponibles. Cero indica que no quedan. Un guion indica un dato desconocido. QuotaDesk no los consume. El fin del periodo de Plus puede diferir de la renovación y de la próxima factura. Confirma los cargos con tu proveedor.
