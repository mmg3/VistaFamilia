# Vista Familia

[Descargar Vista Familia para Windows](https://github.com/mmg3/VistaFamilia/releases/latest/download/VistaFamilia.zip)

Aplicación visible para Windows 11 que registra cambios de programa en primer plano, eventos de sesión e inicios y cierres de Vista Familia. Incluye una extensión opcional para Chrome y Edge.

## Instalación

1. Descarga **VistaFamilia.zip** desde Releases y extrae todo su contenido en una carpeta permanente. Cierra la versión anterior antes de actualizar.
2. Abre **VistaFamilia.exe** y haz doble clic en el icono de la bandeja junto al reloj para ver la ventana en la cuenta que se supervisará. Explica a quien la utiliza qué se registra y qué datos se comparten.
3. En **Configuración**, revisa la contraseña, el inicio con Windows y los canales de envío. El primer inicio normal crea un acceso directo visible. Si cambias de carpeta, desactiva y vuelve a activar el inicio automático.
4. Para el registro web, abre chrome://extensions o edge://extensions, activa el modo de desarrollador y carga la carpeta **Extension** descomprimida. Fija su icono para consultar o exportar las visitas.

## Qué se guarda y comparte

| Opción | Funcionamiento |
| --- | --- |
| Historial local | Hoy y seis días anteriores. Exportación a TXT. |
| Contraseña opcional | Protege el cierre normal, la exportación y los ajustes del programa. |
| Telegram opcional | Resumen diario desde las 08:00 locales del día siguiente con la aplicación abierta. Resumen y, si se autoriza, TXT con títulos y eventos. |
| Correo opcional | Prepara el resumen de ayer para revisarlo y enviarlo desde el cliente de correo. |
| Extensión independiente | Guarda hasta 10 000 visitas durante siete días, con hora y dominio, sin rutas ni parámetros. |

En una instalación nueva los envíos están desactivados. Las actualizaciones conservan las preferencias de la cuenta. El registro de programas se guarda en %LOCALAPPDATA%\VistaFamilia. El usuario de Windows puede acceder a sus archivos y terminar procesos. Usa un bot exclusivo porque la protección de sus credenciales está vinculada a esa misma cuenta.

## Títulos y limpieza

Evento muestra el título de la ventana activa. Cambiar de pestaña o documento puede crear una nueva fila aunque el programa sea el mismo. Los títulos pueden incluir datos sensibles, incluso tras filtrar búsquedas comunes. El TXT los incluye. Informa a quien usa el equipo antes de activar esta versión.

Exportar TXT verifica el archivo y vacía los registros exportados. Los resúmenes pendientes excluyen esas filas. Telegram conserva el modo de solo resumen al actualizar. Para incluir el registro abre Configuración > Telegram · Adjuntar TXT diario y confirma el chat. Solo se borra el día enviado cuando Telegram confirma el archivo en ese chat privado. El TXT incluye horas, programas, títulos y eventos, sin el historial independiente de la extensión. La copia en Telegram no caduca con el registro local. El correo manual y el historial independiente de la extensión no activan esta limpieza. Sigue vigente el máximo de siete días.

## Cómo interpretar el registro

Vista Familia comprueba el foco cada segundo. Puede omitir cambios rápidos. El acceso directo de inicio usa el argumento --login. Una apertura directa es un posible inicio manual. Las señales cada cinco minutos ayudan a detectar interrupciones. Un cierre ausente también puede deberse a un fallo o a un corte de energía.

Consulta la [guía de uso](Guia.txt) para configurar Telegram, interpretar la actividad y desinstalar ambos componentes.

## Desarrollo

Abre [VistaFamilia.sln](VistaFamilia.sln) en Visual Studio con Desarrollo de escritorio de .NET y el paquete de destino .NET Framework 4.8. Selecciona Release y compila la solución. También puedes usar la consola de desarrollador.

~~~powershell
msbuild VistaFamilia.sln /p:Configuration=Release
~~~

Distribuye el ejecutable, Guia.txt y la carpeta Extension de bin/Release. Las pruebas de clasificación y de resumen están en [Tests.cs](Tests.cs).

## Actualizaciones desde GitHub

Desde la versión 3.2.0, al abrir el programa se consulta el último release público. También puedes hacerlo desde Configuración. La descarga se verifica antes de pedir confirmación para instalar y reiniciar. Usa una carpeta con permisos de escritura y conserva el nombre VistaFamilia.exe. Recarga la extensión en el navegador tras una actualización. La carpeta update- guarda la copia anterior.

Para publicar, incrementa la versión en Actualizar.cs y crea la etiqueta vX.Y.Z. Adjunta VistaFamilia.zip y VistaFamilia.zip.sig. La firma RSA PKCS#1 SHA-256 cubre la etiqueta ASCII, un salto de línea LF y los bytes del ZIP. El repositorio contiene únicamente la clave pública. Sin firma válida se conserva la instalación existente.
