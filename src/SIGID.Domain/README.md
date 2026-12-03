# SIGID.Domain

Capa de dominio: entidades, enumeraciones y reglas del negocio. No depende de ninguna otra capa. Desde las correcciones del Sprint 5, `Rules/StockRules` contiene la regla única de los cuatro estados de existencias (agotado S = 0; existencias bajas 0 < S ≤ M; próximo al mínimo M < S ≤ M + 3; sin alerta S > M + 3), con el margen de 3 unidades definido una sola vez en `NearMinimumMargin`.

Inventario de librerías: por carpeta y clase, los espacios de nombres que importa con `using` (separando los propios `SIGID.*` de los de .NET y bibliotecas externas) y los paquetes NuGet reales del `.csproj`. Un `using` no es un paquete: `System.*` y `Microsoft.AspNetCore.*` vienen con .NET. Marcas: **(S4)** Sprint 4 (EP-05), **(Opt)** optimización de la EP-05, **(S5)** Sprint 5 (EP-06 y EP-07), **(C5)** correcciones del Sprint 5. En el Sprint 5 y sus correcciones no se agregó ningún paquete NuGet.

## Paquetes y referencias

No usa paquetes NuGet. Solo el SDK `Microsoft.NET.Sdk` (net9.0).

## Entities

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `Administrator` | — | — | Administrador con acceso a SIGID. Es el único tipo de usuario del sistema. |
| `Category` | — | — | Categoría a la que pertenecen los productos. Relación: Category 1 ──── N Product |
| `InventoryMovement` | `SIGID.Domain.Enums` | — | Movimiento de inventario (entrada o salida) de un producto. Cada movimiento queda registrado para mantener la trazabilidad de las existencias. |
| `Product` **(S5)** **(C5)** | `SIGID.Domain.Enums`, `SIGID.Domain.Rules` | — | Producto gestionado por SIGID. |
| `Sale` | — | — | Venta registrada en el sistema. Cada venta tiene uno o varios productos (detalles). |
| `SaleDetail` | — | — | Producto incluido en una venta y la cantidad vendida. |
| `Supplier` | — | — | Proveedor de productos. Relación: Supplier 1 ──── N Product |
| `SyntheticSalesBatch` **(S4)** | `SIGID.Domain.Enums` | — | Lote de ventas históricas de prueba (datos sintéticos, HU-17). Se guarda aparte de las ventas reales: no es una venta ni mueve el inventario. |
| `SyntheticSalesRecord` **(S4)** | — | — | Cantidad vendida de un producto en un día, dentro de un lote de datos de prueba. Los días sin registro dentro del período del lote significan demanda cero. |

## Enums

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `DemandPattern` **(S4)** | — | — | Comportamiento de demanda usado para generar datos históricos de prueba (HU-17). |
| `MovementType` | — | — | Tipo de movimiento de inventario. Se guarda en la base de datos como texto ("Entry" / "Exit"). |
| `StockStatus` **(C5)** | — | — | Situación de las existencias de un producto frente a su nivel mínimo. Es la única clasificación de SIGID: la usan productos, alertas, reposición y dashboard (regla en StockRules). |

## Rules

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `StockRules` **(C5)** | `SIGID.Domain.Enums` | — | Regla de negocio única para clasificar las existencias (HU-22/HU-23, corrección 04A). S = existencias actuales y M = nivel mínimo configurado, ambos en la unidad de medida del producto. |
