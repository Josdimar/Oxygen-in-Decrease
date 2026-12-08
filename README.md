# Oxygen in Decrease

Juego de supervivencia espacial desarrollado en C# con Raylib.

## Requisitos

- .NET 10 SDK.
- Un sistema con soporte para ventanas gráficas y audio.

## Ejecutar el juego

Desde la carpeta raíz del repositorio, ejecuta:

```powershell
dotnet run --project "Principal\Oxygen in Decrease.csproj"
```

La primera ejecución restaura automáticamente el paquete Raylib-cs. También puedes abrir `Principal\Oxygen in Decrease.csproj` en Visual Studio o VS Code y ejecutar el proyecto desde el IDE.

## Compilar

Para compilar una versión optimizada:

```powershell
dotnet build "Principal\Oxygen in Decrease.csproj" --configuration Release
```

El ejecutable y los recursos necesarios se generan en `Principal\bin\Release\net10.0\`. Para iniciarlo directamente desde la raíz:

```powershell
dotnet run --project "Principal\Oxygen in Decrease.csproj" --configuration Release
```

Los fondos, sprites y archivos de audio se copian al directorio de salida durante la compilación.
