<h1 align="center">
  <img src="logo.png" width="92" alt="Logo de BitacoraInsana"><br>
  BitacoraInsana
</h1>

Widget de escritorio en español para organizar incidencias, desarrollos nuevos, fixes y tareas personales.

<p align="center">
  <img src="captura.png" width="440" alt="BitacoraInsana con cuatro tareas de ejemplo, filtros y estados de avance">
</p>

## Descargar y abrir

Funciona en Windows de 64 bits con .NET Framework 4.8 o posterior.

1. Descarga [BitacoraInsana.exe](../../releases/latest/download/BitacoraInsana.exe).
2. Guarda el archivo en una carpeta de tu equipo y haz doble clic. No requiere instalación.

## Organizar tus tareas

- Escribe un título, elige la categoría y pulsa **Enter** para crear una tarea en estado **Recibido**.
- Usa el lápiz para editar el título, la descripción, la categoría o el estado. Puedes recuperar la última tarea eliminada con **Deshacer eliminación**.
- Cambia el estado desde cada tarjeta. Los estados iniciales son **Recibido**, **En curso**, **En espera**, **Entregado** y **Finalizado**. Con **+ Estado** puedes agregar otros.
- Busca por título o descripción con **Ctrl+F** y filtra por categoría o estado. Para ver las tareas cerradas, selecciona **Finalizado** en el filtro.
- Arrastra la barra superior para mover el widget y los bordes para cambiar su tamaño. La chincheta controla si queda encima de otras ventanas.

La aplicación recuerda la posición y el tamaño. Guarda las tareas en `%LOCALAPPDATA%\Bitacora\tareas.xml` y la posición en `ventana.txt` dentro de la misma carpeta. Los datos se almacenan localmente para cada usuario de Windows.

## Iniciar con Windows (opcional)

1. Crea un acceso directo a `BitacoraInsana.exe`.
2. Pulsa **Win+R**, escribe `shell:startup` y pulsa **Enter**.
3. Copia el acceso directo en la carpeta que se abre. Para desactivar el inicio automático, quita ese acceso directo.

## Compilar desde el código fuente

El widget usa C#, WPF y XAML. Desde la raíz del repositorio, ejecuta en PowerShell

```powershell
.\build.ps1
```

El script usa el compilador de .NET Framework instalado en Windows y genera `dist\BitacoraInsana.exe`.
