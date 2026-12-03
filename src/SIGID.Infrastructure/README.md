# SIGID.Infrastructure

Capa de infraestructura: acceso a SQL Server con EF Core, repositorios, migraciones, hash de contraseñas y el motor de predicción SSA de ML.NET.

Inventario de librerías: por carpeta y clase, los espacios de nombres que importa con `using` (separando los propios `SIGID.*` de los de .NET y bibliotecas externas) y los paquetes NuGet reales del `.csproj`. Un `using` no es un paquete: `System.*` y `Microsoft.AspNetCore.*` vienen con .NET. Marcas: **(S4)** Sprint 4 (EP-05), **(Opt)** optimización de la EP-05, **(S5)** Sprint 5 (EP-06 y EP-07), **(C5)** correcciones del Sprint 5. En el Sprint 5 y sus correcciones no se agregó ningún paquete NuGet.

## Paquetes y referencias

Referencias de proyecto: `SIGID.Application`, `SIGID.Domain`.

| Paquete NuGet | Versión | Uso |
|---|---|---|
| `Microsoft.EntityFrameworkCore` | 9.0.0 | DbContext, consultas LINQ y migraciones. |
| `Microsoft.EntityFrameworkCore.SqlServer` | 9.0.0 | Proveedor de SQL Server (`UseSqlServer`). |
| `Microsoft.Extensions.Configuration.Abstractions` | 9.0.0 | Lectura de la cadena de conexión en `DependencyInjection`. |
| `Microsoft.Extensions.Identity.Core` | 9.0.0 | `PasswordHasher` para el hash de contraseñas (Sprint 3). |
| `Microsoft.ML` | 4.0.3 | `MLContext` y carga de datos para el modelo predictivo (Sprint 4). |
| `Microsoft.ML.TimeSeries` | 4.0.3 | `ForecastBySsa` y `TimeSeriesPredictionEngine`: algoritmo SSA (Sprint 4). |

## (raíz)

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `DependencyInjection` **(S4)** | `SIGID.Application.Interfaces.Forecasting`, `SIGID.Application.Interfaces.Persistence`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Security`, `SIGID.Infrastructure.Forecasting`, `SIGID.Infrastructure.Persistence`, `SIGID.Infrastructure.Persistence.Repositories`, `SIGID.Infrastructure.Security` | `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.Configuration`, `Microsoft.Extensions.DependencyInjection` | Registra el DbContext (SQL Server), los repositorios y el motor SSA en el contenedor de dependencias. |

## Forecasting

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `SsaDemandForecastEngine` **(S4)** **(Opt)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.Interfaces.Forecasting` | `Microsoft.ML`, `Microsoft.ML.Transforms.TimeSeries` | Predicción de demanda con ML.NET y el algoritmo Singular Spectrum Analysis (SSA). Recibe una serie diaria ya preparada (ordenada, sin huecos) y devuelve el pronóstico. |

## Persistence/Configurations

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `AdministratorConfiguration` | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad Administrator (columnas, índices y restricciones). |
| `CategoryConfiguration` | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad Category (columnas, índices y restricciones). |
| `InventoryMovementConfiguration` | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad InventoryMovement (columnas, índices y restricciones). |
| `ProductConfiguration` **(S5)** | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad Product (columnas, índices y restricciones). |
| `SaleConfiguration` | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad Sale (columnas, índices y restricciones). |
| `SaleDetailConfiguration` | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad SaleDetail (columnas, índices y restricciones). |
| `SupplierConfiguration` | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad Supplier (columnas, índices y restricciones). |
| `SyntheticSalesBatchConfiguration` **(S4)** | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad SyntheticSalesBatch (columnas, índices y restricciones). |
| `SyntheticSalesRecordConfiguration` **(S4)** | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders` | Configuración de EF Core de la entidad SyntheticSalesRecord (columnas, índices y restricciones). |

## Persistence

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `EfTransactionRunner` | `SIGID.Application.Interfaces.Persistence` | — | Ejecuta una operación dentro de una transacción de SQL Server. Si la operación falla, se revierte todo lo que hizo. |
| `PersistenceErrors` | `SIGID.Application.Exceptions` | `Microsoft.EntityFrameworkCore` | Guarda los cambios y convierte los errores de base de datos en mensajes comprensibles. Las reglas se validan antes en Application; esto cubre casos poco comunes, como dos usuarios guardando el mismo dato al mismo tiempo. |
| `SigidDbContext` **(S4)** | `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore` | DbContext de EF Core: tablas de SIGID, incluidas las de datos de prueba del Sprint 4. |

## Persistence/Repositories

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `AdministratorRepository` | `SIGID.Application.Interfaces.Repositories`, `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore` | Implementación con EF Core de IAdministratorRepository. |
| `CategoryRepository` **(S5)** | `SIGID.Application.Interfaces.Repositories`, `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore` | Implementación con EF Core de ICategoryRepository. |
| `InventoryMovementRepository` **(Opt)** **(S5)** | `SIGID.Application.DTOs.Reports`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Domain.Entities`, `SIGID.Domain.Enums` | `Microsoft.EntityFrameworkCore` | Implementación con EF Core de IInventoryMovementRepository. |
| `ProductRepository` **(S5)** | `SIGID.Application.DTOs.Inventory`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore` | Implementación con EF Core de IProductRepository. |
| `SaleRepository` **(S4)** **(Opt)** **(S5)** **(C5)** | `SIGID.Application.DTOs.Reports`, `SIGID.Application.DTOs.Sales`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore` | Implementación con EF Core de ISaleRepository. |
| `SearchPattern` **(S5)** | — | — | Patrón LIKE escapado para las búsquedas (Productos, Categorías, Proveedores y alertas). |
| `SupplierRepository` **(S5)** | `SIGID.Application.Interfaces.Repositories`, `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore` | Implementación con EF Core de ISupplierRepository. |
| `SyntheticSalesRepository` **(S4)** | `SIGID.Application.Interfaces.Repositories`, `SIGID.Domain.Entities` | `Microsoft.EntityFrameworkCore` | Implementación con EF Core de ISyntheticSalesRepository. |

## Security

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `PasswordHashingService` | `SIGID.Application.Interfaces.Security`, `SIGID.Domain.Entities` | `Microsoft.AspNetCore.Identity` | Usa el PasswordHasher oficial de ASP.NET Core Identity (PBKDF2 con sal aleatoria). |

## Persistence/Migrations

Migraciones generadas por EF Core (`using Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Migrations`, `Microsoft.EntityFrameworkCore.Infrastructure`). No se modificaron las anteriores.

- `20261001173638_InitialCreate.cs`
- `20261008150000_Sprint2Inventory.cs`
- `20261020150000_Sprint3SalesAuth.cs`
- `20261106193543_Sprint4DemandForecast.cs` **(S4)**
- `20261119150949_Sprint5MinimumStockAlerts.cs` **(S5)**
- `SigidDbContextModelSnapshot.cs` **(S4)** **(S5)**
