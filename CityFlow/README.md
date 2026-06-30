# CityFlow — Simulador de Tráfico Urbano
## Bogotá · Usaquén / Chapinero

---

## Requisitos previos
- Visual Studio 2022 (Community o superior)
- .NET 8 SDK
- PostgreSQL 15 o superior instalado en tu PC

---

## Pasos para ejecutar

### 1. Instalar PostgreSQL
- Descarga desde: https://www.postgresql.org/download/windows/
- Durante la instalación, anota tu contraseña del usuario `postgres`
- Puerto por defecto: 5432

### 2. Crear la base de datos
Abre pgAdmin o la terminal de PostgreSQL y ejecuta:
```sql
CREATE DATABASE cityflow_db;
```

### 3. Configurar la conexión
Abre `CityFlow/appsettings.json` y reemplaza:
```
"Password=TU_CONTRASEÑA_AQUI"
```
con tu contraseña real de PostgreSQL.

### 4. Abrir el proyecto
- Abre `CityFlow.sln` con Visual Studio 2022

### 5. Restaurar paquetes NuGet
Visual Studio los restaura automáticamente. Si no:
- Ve a Herramientas → Administrador de paquetes NuGet → Consola
- Escribe: `dotnet restore`

### 6. Crear las tablas (migración)
En la Consola del Administrador de paquetes (Tools → NuGet → Package Manager Console):
```
Add-Migration InitialCreate
Update-Database
```
Esto crea todas las tablas en cityflow_db automáticamente.

### 7. Ejecutar
Presiona F5 o el botón verde ▶ en Visual Studio.
La app abre en https://localhost:XXXX

---

## Módulos incluidos

| Módulo | URL |
|--------|-----|
| Mapa principal + rutas | / |
| Gestión de eventos | /Event |
| Reportar incidente (voz/texto) | /Report/Create |
| Dashboard estadísticas | /Stats/Dashboard |

---

## Tecnologías
- ASP.NET Core 8 MVC
- PostgreSQL + Entity Framework Core
- Leaflet.js + OpenStreetMap
- OSRM (router.project-osrm.org) para rutas reales
- Web Speech API para reportes de voz (Chrome)
- AJAX polling cada 5 segundos para tiempo real

---

## Zona cubierta
Coordenadas centradas en Usaquén / Chapinero, Bogotá:
- Centro: 4.6690, -74.0540
- Zoom inicial: 14
