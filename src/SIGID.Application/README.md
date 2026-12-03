# SIGID.Application

Capa de aplicación: DTOs, contratos (interfaces) y servicios con las reglas del negocio. Depende solo de SIGID.Domain.

Inventario de librerías: por carpeta y clase, los espacios de nombres que importa con `using` (separando los propios `SIGID.*` de los de .NET y bibliotecas externas) y los paquetes NuGet reales del `.csproj`. Un `using` no es un paquete: `System.*` y `Microsoft.AspNetCore.*` vienen con .NET. Marcas: **(S4)** Sprint 4 (EP-05), **(Opt)** optimización de la EP-05, **(S5)** Sprint 5 (EP-06 y EP-07), **(C5)** correcciones del Sprint 5. En el Sprint 5 y sus correcciones no se agregó ningún paquete NuGet.

## Paquetes y referencias

No usa paquetes NuGet: `System.Globalization` y los demás `System.*` forman parte de .NET. Solo el SDK `Microsoft.NET.Sdk` (net9.0). Referencia de proyecto: `SIGID.Domain`. Expone sus clases internas a `SIGID.Application.Tests` con `InternalsVisibleTo`.

## Configuration

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `DemandForecastOptions` **(S4)** **(Opt)** | — | — | Parámetros del análisis y de la predicción de demanda (sección "DemandForecast"). Están todos aquí para no repartir números sueltos por el código. Ver docs/EP-05_Modelo_SSA.md y docs/EP-05_Optimizacion.md para la explicación de cada uno. |
| `SyntheticDataOptions` **(S4)** | — | — | Configuración del generador de datos históricos de prueba (sección "SyntheticData"). |

## DTOs/Authentication

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `AuthenticationResultDto` | — | — | Resultado de la autenticación. Nunca incluye la contraseña ni el hash. |
| `InitialAdministratorDto` | — | — | Datos de la cuenta inicial del administrador. Se leen de la configuración externa (secretos de desarrollo o variables de entorno), nunca del código fuente. |
| `InitialAdministratorResult` | — | — | Resultado de crear la cuenta inicial del administrador. |
| `LoginDto` | — | — | Credenciales que envía el administrador para iniciar sesión. |

## DTOs

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `CategoryDto` | — | — | Datos de una categoría para las pantallas y servicios. |
| `DashboardSummaryDto` **(S5)** | `SIGID.Application.DTOs.Dashboard` | — | Indicadores del dashboard calculados a partir de los datos reales. |
| `InventoryMovementDto` | `SIGID.Domain.Enums` | — | Movimiento de inventario listo para mostrarse en listados e historial. |
| `MovementFilterDto` | `SIGID.Domain.Enums` | — | Filtros del historial de movimientos. Los valores nulos no filtran. |
| `PagedResultDto` **(Opt)** | — | — | Una página de resultados de un listado grande (historiales). |
| `ProductDto` **(S5)** | `SIGID.Domain.Enums` | — | Objeto de transferencia de datos de producto entre la capa Web y Application. |
| `RegisterMovementDto` | — | — | Datos para registrar una entrada o una salida de inventario. El tipo de movimiento lo define el método del servicio que se use. |
| `SupplierDto` | — | — | Datos de un proveedor para las pantallas y servicios. |

## DTOs/Dashboard

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `DashboardDtos` **(S5)** **(C5)** | `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Inventory`, `SIGID.Application.DTOs.Replenishment`, `SIGID.Application.DTOs.Reports` | — | Período de los indicadores de ventas y movimientos (HU-25). Sin fechas: últimos 30 días. |

## DTOs/Demand

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `DemandDataAvailabilityDto` **(S4)** **(Opt)** | — | — | Estado del historial de un producto frente al modelo predictivo (HU-21). |
| `DemandEvaluationDtos` **(S4)** **(Opt)** | — | — | Resultado de comparar SSA con el modelo de referencia, según el MAE del período evaluado. |
| `DemandForecastDtos` **(S4)** **(Opt)** | — | — | Solicitud de predicción (HU-19 / HU-20). |
| `DemandProfileDto` **(Opt)** | — | — | Comportamiento de las ventas de un producto en el historial de entrenamiento. |
| `DemandSeriesDto` **(S4)** | — | — | Cantidad vendida de un producto en un día. |
| `HistoricalSalesGenerationDto` **(S4)** | `SIGID.Domain.Enums` | — | Parámetros para generar datos históricos de prueba (HU-17). |
| `SalesAnalysisDtos` **(S4)** | — | — | Filtros del análisis histórico de ventas (HU-18). |
| `SalesDataSource` **(S4)** | — | — | Origen de los datos históricos. Nunca se mezclan: cada consulta usa uno solo. |
| `TrainingPeriod` **(Opt)** | — | — | Historial que se usa para entrenar el modelo. Los períodos relativos se cuentan hacia atrás desde el último día de entrenamiento permitido (ayer en la predicción; el día anterior al período evaluado en la evaluación). |

## DTOs/Inventory

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `InventoryAlertDtos` **(S5)** **(C5)** | — | — | Tipo de alerta de inventario (HU-23 y corrección 04A). El valor también es la prioridad: 1 es la más urgente. |
| `ProductStockLevelDto` **(S5)** **(C5)** | — | — | Existencias actuales y nivel mínimo de un producto, obtenidos en una sola consulta (HU-22, TASK 22.10). Lo usan las alertas (HU-23), las recomendaciones (HU-24) y el dashboard (EP-07). |

## DTOs/Replenishment

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `ReplenishmentDtos` **(S5)** **(C5)** | `SIGID.Domain.Enums`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Inventory` | — | Cómo se calculó la cantidad sugerida. |

## DTOs/Reports

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `InventoryMovementReportDtos` **(S5)** | `SIGID.Domain.Enums` | — | Filtros del reporte de movimientos (HU-26). MovementType null = entradas y salidas. |
| `ReportCommonDtos` **(S5)** | — | — | Período de un reporte o indicador. Las fechas incluyen el día completo. |
| `SalesReportDtos` **(S5)** **(C5)** | `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Sales` | — | Filtros del reporte de ventas (HU-26). |

## DTOs/Sales

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `RegisterSaleDto` | — | — | Datos para registrar una venta. |
| `SaleDto` | — | — | Venta registrada con sus productos. |
| `SaleHistoryDto` | — | — | Fila del historial de ventas. |
| `SaleRegistrationResultDto` | — | — | Resultado del registro de una venta: la venta guardada o los errores que la impidieron. |

## Exceptions

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `BusinessException` | — | — | Error de regla de negocio. El mensaje se muestra tal cual al usuario. PropertyName indica el campo del formulario relacionado (si aplica). |

## Interfaces/Forecasting

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `IDemandForecastEngine` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Motor de predicción de series temporales. La implementación con ML.NET (SSA) está en Infrastructure, así Application no depende de ML.NET. |

## Interfaces/Persistence

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `ITransactionRunner` | — | — | Ejecuta varias operaciones de base de datos como una sola transacción. Si la operación termina bien se confirma; si lanza una excepción se revierte todo. La implementación con Entity Framework está en Infrastructure. |

## Interfaces/Repositories

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `IAdministratorRepository` | `SIGID.Domain.Entities` | — | Contrato de acceso a los administradores. |
| `ICategoryRepository` **(S5)** | `SIGID.Domain.Entities` | — | Contrato de acceso a las categorías (con búsqueda desde el Sprint 5). |
| `IInventoryMovementRepository` **(Opt)** **(S5)** | `SIGID.Application.DTOs.Reports`, `SIGID.Domain.Entities`, `SIGID.Domain.Enums` | — | Contrato de acceso a los movimientos de inventario (historial por páginas y, desde el Sprint 5, conteos y totales por período calculados en la base de datos). |
| `IProductRepository` **(S5)** | `SIGID.Application.DTOs.Inventory`, `SIGID.Domain.Entities` | — | Contrato de acceso a los productos. En el Sprint 5: búsqueda, existencias con nivel mínimo y guardado solo del mínimo. |
| `ISaleRepository` **(S4)** **(Opt)** **(S5)** **(C5)** | `SIGID.Application.DTOs.Reports`, `SIGID.Application.DTOs.Sales`, `SIGID.Domain.Entities` | — | Contrato de acceso a las ventas. En el Sprint 4 se agregaron las cantidades diarias por producto y la fecha de la primera venta; en la optimización, la primera venta de un producto y el historial por páginas; en el Sprint 5, los totales del período para el dashboard y los reportes. |
| `ISupplierRepository` **(S5)** | `SIGID.Domain.Entities` | — | Contrato de acceso a los proveedores (con búsqueda desde el Sprint 5). |
| `ISyntheticSalesRepository` **(S4)** | `SIGID.Domain.Entities` | — | Implementación con EF Core de IISyntheticSalesRepository. |

## Interfaces/Security

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `IPasswordHashingService` | — | — | Genera y verifica hashes de contraseñas. Se implementa con PasswordHasher de ASP.NET Core. |

## Interfaces/Services

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `IAuthenticationService` | `SIGID.Application.DTOs.Authentication` | — | Contrato del inicio de sesión del administrador. |
| `ICategoryService` **(S5)** | `SIGID.Application.DTOs` | — | Contrato del servicio de categorías (con búsqueda desde el Sprint 5). |
| `IDashboardService` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Dashboard` | — | Contrato del dashboard: indicadores generales (HU-25) y sección predictiva (HU-27). |
| `IDemandForecastEvaluationService` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Evaluación de la precisión del modelo predictivo (HU-21). |
| `IDemandForecastService` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Predicción de demanda por producto con ML.NET/SSA (HU-19, HU-20). |
| `IDemandHistoryService` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Prepara la serie diaria de ventas de un producto (real o de prueba) para el análisis y el modelo. |
| `IInventoryAlertService` **(S5)** | `SIGID.Application.DTOs.Inventory` | — | Contrato de las alertas de inventario (HU-23). |
| `IInventoryService` **(Opt)** | `SIGID.Domain.Enums`, `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Sales` | — | Contrato del servicio de entradas, salidas e historial (con versión por páginas). |
| `IProductService` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Inventory` | — | Contrato del servicio de productos (con búsqueda y nivel mínimo desde el Sprint 5). |
| `IReplenishmentRecommendationService` **(S5)** | `SIGID.Application.DTOs.Replenishment` | — | Contrato de las recomendaciones de reposición (HU-24). |
| `IReportService` **(S5)** | `SIGID.Application.DTOs.Reports` | — | Contrato de los reportes por períodos (HU-26). |
| `ISaleService` **(Opt)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Sales` | — | Contrato del registro e historial de ventas (con versión por páginas). |
| `ISalesAnalysisService` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Análisis histórico de ventas por producto (HU-18). |
| `ISupplierService` **(S5)** | `SIGID.Application.DTOs` | — | Contrato del servicio de proveedores (con búsqueda desde el Sprint 5). |
| `ISyntheticSalesService` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Generación y consulta de datos históricos de prueba (HU-17). |

## Services/Authentication

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `AuthenticationService` | `SIGID.Application.DTOs.Authentication`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Security`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Entities` | `System.Text.RegularExpressions` | Autenticación del administrador (HU-11). |

## Services/Categories

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `CategoryService` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Entities` | — | Lógica de negocio de categorías (HU-06). |

## Services/Dashboard

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `DashboardService` **(S5)** **(C5)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Dashboard`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Inventory`, `SIGID.Application.DTOs.Replenishment`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Application.Services.Demand`, `SIGID.Application.Services.Inventory`, `SIGID.Application.Services.Products`, `SIGID.Application.Services.Reports`, `SIGID.Domain.Enums` | — | Calcula los indicadores del dashboard a partir de los datos almacenados (HU-25) y coordina el gráfico de demanda, las alertas y las recomendaciones (HU-27) reutilizando sus servicios. Solo consulta: no modifica productos, existencias, ventas ni movimientos. |

## Services/Demand

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `ChronologicalSplit` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Divide una serie diaria en entrenamiento y evaluación respetando el orden del tiempo (HU-21). Los últimos días se reservan para evaluar; nunca se usan particiones aleatorias. |
| `DemandDataRules` **(S4)** **(Opt)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand` | — | Reglas para decidir si el historial de un producto permite pronosticar y evaluar (HU-19 / HU-21). |
| `DemandForecastEvaluationService` **(S4)** **(Opt)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Forecasting`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services` | — | Evalúa la precisión del modelo SSA con datos conocidos (HU-21). Reserva los últimos días del historial, entrena solo con los anteriores, pronostica los días reservados y compara con lo que realmente pasó y con un modelo de referencia. |
| `DemandForecastService` **(S4)** **(Opt)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Forecasting`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services` | — | Coordina la predicción de demanda (HU-19): obtiene el historial, valida que alcance, entrena el modelo SSA (a través de IDemandForecastEngine) y prepara los resultados. No modifica ventas, existencias ni movimientos. |
| `DemandHistoryService` **(S4)** **(Opt)** | `SIGID.Application.DTOs.Demand`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services` | — | Arma la serie diaria de ventas de un producto, usada por el análisis (HU-18), la predicción (HU-19) y la evaluación (HU-21). |
| `DemandProfileRules` **(Opt)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand` | — | Clasifica el comportamiento de las ventas según la proporción de días con ventas. |
| `ForecastMetrics` **(S4)** | `SIGID.Application.DTOs.Demand` | — | Métricas de precisión (HU-21). Fórmulas, con e = real − estimado y n días evaluados: - MAE  = Σ|e| / n - RMSE = √(Σe² / n) - WAPE = Σ|e| / Σ|real| × 100 (no se puede calcular si en el período no hubo ventas). |
| `SalesAnalysisService` **(S4)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services` | — | Análisis histórico de ventas por producto (HU-18). Solo consulta: no modifica nada. |
| `SyntheticSalesService` **(S4)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Entities`, `SIGID.Domain.Enums` | — | Genera y consulta datos históricos de ventas de prueba (HU-17). Los datos se guardan en tablas propias: no crean ventas, no cambian existencias ni registran movimientos de inventario. |
| `TrainingPeriodRange` **(Opt)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand` | — | Convierte la opción «Historial de entrenamiento» en fechas concretas (predicción y evaluación). |

## Services/Inventory

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `InventoryAlertService` **(S5)** **(C5)** | `SIGID.Domain.Enums`, `SIGID.Application.DTOs.Inventory`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services` | — | Calcula las alertas al consultar, con las existencias y los mínimos actuales (HU-23). Así las alertas siempre reflejan entradas, salidas, ventas y cambios de mínimo sin guardar registros aparte. |
| `InventoryService` **(Opt)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Sales`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Entities`, `SIGID.Domain.Enums` | — | Lógica de negocio de entradas, salidas e historial de inventario (HU-08, HU-09 y HU-10). También procesa las salidas generadas por las ventas (HU-15) con las mismas reglas. |
| `StockLevelRules` **(S5)** **(C5)** | `SIGID.Application.DTOs.Inventory`, `SIGID.Domain.Enums`, `SIGID.Domain.Rules` | — | Acceso desde Application a la regla única de clasificación de existencias (SIGID.Domain.Rules.StockRules). Las alertas, las recomendaciones y el dashboard la usan para no repetir la lógica. |

## Services/Products

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `ProductService` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Inventory`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Entities` | — | Lógica de negocio de productos (HU-05). |
| `UnitOfMeasureRules` **(S5)** | — | — | Reglas de las unidades de medida usadas en SIGID (HU-22 y HU-24). |

## Services/Replenishment

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `ReplenishmentCalculator` **(S5)** | `SIGID.Application.DTOs.Replenishment` | — | Fórmula de reposición de la HU-24 (TASK 24.2 y 24.4): Cantidad objetivo    = Demanda estimada del horizonte + Nivel mínimo Cantidad recomendada = Máximo(0, Cantidad objetivo − Existencias actuales) En unidades indivisibles la cantidad positiva se redondea hacia arriba a la unidad siguiente, para no sugerir menos de lo necesario. No depende del modelo: se prueba con valores conocidos. |
| `ReplenishmentRecommendationService` **(S5)** **(C5)** | `SIGID.Domain.Enums`, `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Inventory`, `SIGID.Application.DTOs.Replenishment`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Application.Services.Inventory`, `SIGID.Application.Services.Products` | — | Coordina existencias, nivel mínimo, alertas y predicción para sugerir cantidades de reposición (HU-24). La demanda la calcula IDemandForecastService (SSA de la EP-05); aquí no se entrena ningún modelo propio. |

## Services/Reports

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `ReportPeriodRules` **(S5)** | `SIGID.Application.DTOs.Reports` | — | Validación común del período de los indicadores del dashboard (HU-25) y de los reportes (HU-26), para que ambos cuenten exactamente los mismos registros. |
| `ReportService` **(S5)** **(C5)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Reports`, `SIGID.Application.DTOs.Sales`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Enums` | — | Reportes de ventas y movimientos por períodos (HU-26). Los listados reutilizan los historiales existentes (HU-16 y EP-03); los totales se calculan en la base de datos con las mismas consultas que usa el dashboard (HU-25), para que ambos coincidan. |

## Services/Sales

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `SaleService` **(Opt)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Sales`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Persistence`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Entities` | — | Registro de ventas (HU-14), actualización del inventario por ventas (HU-15) e historial de ventas (HU-16). |

## Services/Suppliers

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `SupplierService` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Repositories`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Entities` | `System.Text.RegularExpressions` | Lógica de negocio de proveedores (HU-07). |
