# SIGID.Web

Capa de presentación: ASP.NET Core MVC con vistas Razor, controladores, ViewModels, seguridad por cookies y estilos.

Inventario de librerías: por carpeta y clase, los espacios de nombres que importa con `using` (separando los propios `SIGID.*` de los de .NET y bibliotecas externas) y los paquetes NuGet reales del `.csproj`. Un `using` no es un paquete: `System.*` y `Microsoft.AspNetCore.*` vienen con .NET. Marcas: **(S4)** Sprint 4 (EP-05), **(Opt)** optimización de la EP-05, **(S5)** Sprint 5 (EP-06 y EP-07), **(C5)** correcciones del Sprint 5. En el Sprint 5 y sus correcciones no se agregó ningún paquete NuGet.

## Paquetes y referencias

SDK `Microsoft.NET.Sdk.Web` (incluye el framework `Microsoft.AspNetCore.App`). Referencias de proyecto: `SIGID.Application`, `SIGID.Infrastructure`.

| Paquete NuGet | Versión | Uso |
|---|---|---|
| `Microsoft.EntityFrameworkCore.Tools` | 9.0.0 | Comandos de migraciones (`Add-Migration`, `Update-Database`, `dotnet ef`). Solo en tiempo de desarrollo. |

## Controllers

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `AccountController` | `SIGID.Web.ViewModels` | `System.Security.Claims`, `Microsoft.AspNetCore.Authentication`, `Microsoft.AspNetCore.Authentication.Cookies`, `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc`, `AdminAuthenticationService = SIGID.Application.Interfaces.Services.IAuthenticationService` | Inicio y cierre de sesión del administrador (HU-12). La verificación de credenciales la hace IAuthenticationService. |
| `CategoriesController` **(S5)** | `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Gestión de categorías, HU-06 (crear, consultar, editar y eliminar). |
| `DashboardController` **(S5)** **(C5)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Dashboard`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewComponents`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Dashboard con indicadores calculados a partir de los datos reales (HU-25) y la sección de demanda prevista, alertas y recomendaciones (HU-27). Toda la lógica está en IDashboardService. |
| `DemandForecastController` **(S4)** **(Opt)** | `SIGID.Application.Configuration`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Consulta de predicciones de demanda (HU-20). El pronóstico lo calcula IDemandForecastService (modelo SSA de la HU-19); este controlador solo recibe los filtros y prepara la vista. |
| `ForecastEvaluationController` **(S4)** | `SIGID.Application.Configuration`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Evaluación de la precisión del modelo predictivo (HU-21). La evaluación la hace IDemandForecastEvaluationService; aquí solo se reciben los filtros y se muestra el resultado. |
| `HomeController` **(C5)** | — | `System.Diagnostics`, `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Redirige la ruta raíz al Dashboard (corrección 01) y muestra la página de error. |
| `InventoryAlertsController` **(S5)** **(C5)** | `SIGID.Application.DTOs.Inventory`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.ViewComponents`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Consulta de alertas de productos agotados o con existencias bajas (HU-23). Las alertas las calcula IInventoryAlertService; aquí solo se reciben los filtros. |
| `InventoryController` **(Opt)** **(C5)** | `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Services`, `SIGID.Domain.Enums`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Entradas y salidas. La ruta antigua del historial redirige al reporte de movimientos con sus filtros. |
| `ProductsController` **(S5)** | `SIGID.Application.Services.Inventory`, `SIGID.Application.Services.Products`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc`, `Microsoft.AspNetCore.Mvc.Rendering`, `System.Globalization` | Gestión de productos (HU-05). Flujo: View → Controller → Service (Application) → Repository (Infrastructure) → SQL Server. |
| `ReplenishmentController` **(S5)** **(C5)** | `SIGID.Application.Configuration`, `SIGID.Application.DTOs.Replenishment`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Recomendaciones de reposición (HU-24). Los cálculos los hace IReplenishmentRecommendationService con la predicción de la EP-05; este controlador no accede a la base de datos ni ejecuta SSA. |
| `ReportsController` **(S5)** **(C5)** | `SIGID.Application.DTOs.Reports`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Reportes de ventas y movimientos por períodos (HU-26). Solo consulta: los cálculos están en IReportService. |
| `SalesAnalysisController` **(S4)** | `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Análisis histórico de ventas por producto (HU-18). Solo consulta: no modifica ventas ni existencias. |
| `SalesController` **(Opt)** **(C5)** | `SIGID.Application.DTOs.Sales`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Registro y detalle de ventas. La ruta antigua del historial redirige al reporte de ventas con sus filtros; el detalle vuelve al reporte con `returnUrl` local. |
| `SuppliersController` **(S5)** | `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.Extensions`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Gestión de proveedores, HU-07 (crear, consultar, editar y eliminar). |
| `SyntheticDataController` **(S4)** | `SIGID.Application.Configuration`, `SIGID.Application.Interfaces.Services`, `SIGID.Web.ViewModels` | `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Mvc` | Herramienta de desarrollo para generar datos históricos de prueba (HU-17). Solo existe cuando SyntheticData:Enabled es true y la aplicación corre en Development; en cualquier otro caso responde 404. Requiere sesión iniciada. |

## Extensions

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `DemandCharts` **(S4)** **(S5)** | `SIGID.Application.DTOs.Dashboard`, `SIGID.Application.DTOs.Demand`, `SIGID.Web.ViewModels` | — | Prepara los datos de los gráficos a partir de los resultados de los servicios. Solo reordena valores para dibujarlos; no los modifica. |
| `DemandFormat` **(S4)** **(Opt)** **(C5)** | `SIGID.Application.DTOs.Demand`, `SIGID.Domain.Enums` | `System.Globalization` | Textos y formatos de las pantallas de demanda (EP-05). |
| `ModelStateExtensions` | `SIGID.Application.Exceptions` | `Microsoft.AspNetCore.Mvc.ModelBinding` | Muestra los errores de negocio en el formulario. |
| `QuantityFormat` **(S5)** | `SIGID.Application.DTOs.Reports`, `SIGID.Application.Services.Products` | `System.Globalization` | Formatea cantidades de varios productos sin sumar unidades de medida distintas. También reúne el formato de los números de las pantallas del Sprint 5 (conteos, cantidades y estimaciones), para que todas usen el mismo criterio. Solo cambia la presentación: los valores guardados no se redondean. |

## (raíz)

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `Program` **(S4)** **(S5)** | `SIGID.Application.Configuration`, `SIGID.Application.Interfaces.Services`, `SIGID.Application.Services.Authentication`, `SIGID.Application.Services.Categories`, `SIGID.Application.Services.Dashboard`, `SIGID.Application.Services.Demand`, `SIGID.Application.Services.Inventory`, `SIGID.Application.Services.Products`, `SIGID.Application.Services.Replenishment`, `SIGID.Application.Services.Reports`, `SIGID.Application.Services.Sales`, `SIGID.Application.Services.Suppliers`, `SIGID.Infrastructure`, `SIGID.Web.Security` | `Microsoft.AspNetCore.Authentication.Cookies`, `Microsoft.AspNetCore.Authorization`, `Microsoft.Extensions.Options` | Arranque de la aplicación: MVC (con mensajes de conversión en español), servicios de Application (incluidos los del Sprint 5), autenticación, autorización y opciones de la EP-05. |

## Security

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `AdministratorCookieEvents` | — | `System.Security.Claims`, `Microsoft.AspNetCore.Authentication`, `Microsoft.AspNetCore.Authentication.Cookies`, `AdminAuthenticationService = SIGID.Application.Interfaces.Services.IAuthenticationService` | Eventos de la cookie de autenticación. |
| `InitialAdministratorSetup` | `SIGID.Application.DTOs.Authentication`, `SIGID.Application.Exceptions`, `SIGID.Application.Interfaces.Services` | — | Crea la cuenta del primer administrador al iniciar la aplicación, a partir de la sección "InitialAdministrator" de la configuración (User Secrets o variables de entorno; nunca appsettings.json). Solo actúa si todavía no existe ningún administrador. |
| `MemorySessionTicketStore` | — | `Microsoft.AspNetCore.Authentication`, `Microsoft.AspNetCore.Authentication.Cookies`, `Microsoft.Extensions.Caching.Memory` | Guarda la sesión del administrador en el servidor; la cookie solo lleva una clave aleatoria. Al cerrar sesión la entrada se elimina, por lo que una copia anterior de la cookie deja de servir. |

## ViewComponents

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `AlertBadgeViewComponent` **(C5)** | `SIGID.Application.DTOs.Inventory`, `SIGID.Application.Interfaces.Services` | `Microsoft.AspNetCore.Mvc` | Insignia con el total de productos activos con alerta junto a «Alertas» en el menú (corrección 03). Usa el servicio de alertas de la HU-23: cuenta agotados, existencias bajas y próximos al mínimo, cada producto una vez. |

## ViewModels

| Clase | `using` propios | `using` de .NET / bibliotecas | Uso |
|---|---|---|---|
| `CategoryViewModel` | `SIGID.Application.DTOs` | `System.ComponentModel.DataAnnotations` | Formulario de categorías. |
| `DashboardViewModel` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Dashboard`, `SIGID.Application.DTOs.Demand` | — | Filtros del dashboard: período de los indicadores (HU-25) y gráfico de demanda (HU-27). |
| `DemandChartViewModel` **(S4)** **(S5)** | — | — | Tipo de línea del gráfico. Cada tipo tiene su color y estilo en site.css. |
| `DemandForecastFilterViewModel` **(S4)** **(Opt)** | `SIGID.Application.DTOs.Demand` | — | Parámetros de la consulta de predicciones (HU-20). |
| `DemandForecastPeriodViewModel` **(S4)** | — | — | Un día pronosticado, tal como lo devuelve el servicio predictivo. |
| `DemandForecastViewModel` **(S4)** **(Opt)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Demand` | — | Pantalla de consulta de predicciones de demanda (HU-20). Los valores se copian del resultado del servicio; aquí no se calcula ningún pronóstico. |
| `ForecastEvaluationViewModel` **(S4)** **(Opt)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Demand` | — | Filtros y resultados de la evaluación de precisión del modelo (HU-21). |
| `InventoryAlertsViewModel` **(S5)** | `SIGID.Application.DTOs.Inventory` | — | Pantalla de alertas de inventario (HU-23). |
| `LoginViewModel` | `SIGID.Application.DTOs.Authentication` | `System.ComponentModel.DataAnnotations` | Formulario de inicio de sesión (HU-12). |
| `MovementFormViewModel` | `SIGID.Application.DTOs`, `SIGID.Domain.Enums` | `System.ComponentModel.DataAnnotations` | Formulario de registro de una entrada o salida de inventario. |
| `MovementListViewModel` **(Opt)** | `SIGID.Application.DTOs`, `SIGID.Domain.Enums` | — | Listado de entradas o de salidas de inventario. |
| `PagerViewModel` **(Opt)** | — | — | Datos de la paginación de un historial (se conserva el resto de los filtros en los enlaces). |
| `ProductDetailsViewModel` **(S5)** **(C5)** | `SIGID.Domain.Enums`, `SIGID.Application.DTOs.Inventory` | — | Detalle de un producto con su nivel mínimo (HU-22). |
| `ProductViewModel` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Domain.Enums` | `System.ComponentModel.DataAnnotations`, `Microsoft.AspNetCore.Mvc.Rendering` | Modelo de la vista de productos con las validaciones del formulario. Las mismas reglas se vuelven a validar en ProductService. |
| `RegisterSaleDetailViewModel` | `SIGID.Application.DTOs` | `System.ComponentModel.DataAnnotations` | Una línea de la venta: producto y cantidad. |
| `RegisterSaleViewModel` | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Sales` | `System.ComponentModel.DataAnnotations`, `Microsoft.AspNetCore.Mvc.ModelBinding` | Formulario de registro de una venta (HU-14). |
| `ReplenishmentViewModel` **(S5)** **(C5)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Replenishment` | — | Filtros de las recomendaciones de reposición (se leen de la URL para poder compartirlas y volver). |
| `ReportsViewModel` **(S5)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Reports`, `SIGID.Domain.Enums` | — | Filtros de la pantalla de reportes (HU-26). Se leen de la URL para conservarlos. |
| `SalesAnalysisViewModel` **(S4)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Demand` | — | Filtros y resultados del análisis histórico de ventas (HU-18). |
| `SearchBarViewModel` **(S5)** | — | — | Barra de búsqueda de los listados de Productos, Categorías y Proveedores (mismo diseño en los tres). |
| `SupplierViewModel` | `SIGID.Application.DTOs` | `System.ComponentModel.DataAnnotations` | Formulario de proveedores. |
| `SyntheticDataViewModel` **(S4)** | `SIGID.Application.DTOs`, `SIGID.Application.DTOs.Demand`, `SIGID.Domain.Enums` | — | Herramienta de desarrollo para generar datos históricos de prueba (HU-17). |
| `TrainingPeriodFieldsViewModel` **(Opt)** | `SIGID.Application.DTOs.Demand` | — | Datos del selector «Historial de entrenamiento» (compartido por Predicción y Precisión del modelo). |

## Views (Razor)

Las vistas importan por defecto lo indicado en `Views/_ViewImports.cshtml` (`SIGID.Web`, `SIGID.Web.ViewModels`, `SIGID.Web.Extensions` desde el Sprint 5, `SIGID.Application.DTOs`, `SIGID.Domain.Enums` y los Tag Helpers de `Microsoft.AspNetCore.Mvc.TagHelpers`). Se listan las directivas `@using` propias de cada vista.

| Vista | `@using` |
|---|---|
| `Views/Account/Login.cshtml` **(IV)** | — |
| `Views/Categories/Create.cshtml` | — |
| `Views/Categories/Delete.cshtml` | — |
| `Views/Categories/Edit.cshtml` | — |
| `Views/Categories/Index.cshtml` **(S5)** | — |
| `Views/Categories/_CategoryForm.cshtml` | — |
| `Views/Dashboard/Index.cshtml` **(S5)** **(C5)** | `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Inventory`, `SIGID.Application.DTOs.Replenishment` |
| `Views/DemandForecast/Index.cshtml` **(S4)** **(Opt)** | `SIGID.Application.DTOs.Demand`, `SIGID.Web.Extensions` |
| `Views/ForecastEvaluation/Index.cshtml` **(S4)** **(Opt)** | `SIGID.Application.DTOs.Demand`, `SIGID.Web.Extensions` |
| `Views/Inventory/CreateEntry.cshtml` | — |
| `Views/Inventory/CreateExit.cshtml` | — |
| `Views/Inventory/Entries.cshtml` | — |
| `Views/Inventory/Exits.cshtml` | — |
| `Views/Inventory/_MovementForm.cshtml` | — |
| `Views/Inventory/_MovementList.cshtml` **(Opt)** **(C5)** | — |
| `Views/InventoryAlerts/Index.cshtml` **(S5)** **(C5)** | `SIGID.Application.DTOs.Inventory` |
| `Views/Products/Create.cshtml` | — |
| `Views/Products/Details.cshtml` **(S5)** **(C5)** | `SIGID.Application.DTOs.Inventory` |
| `Views/Products/Edit.cshtml` | — |
| `Views/Products/Index.cshtml` **(S5)** | — |
| `Views/Products/_ProductForm.cshtml` **(S5)** | — |
| `Views/Replenishment/Index.cshtml` **(S5)** **(C5)** | `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Inventory`, `SIGID.Application.DTOs.Replenishment` |
| `Views/Reports/Index.cshtml` **(S5)** **(C5)** | `SIGID.Application.DTOs.Demand`, `SIGID.Application.DTOs.Reports` |
| `Views/Sales/Create.cshtml` **(C5)** | `SIGID.Web.Extensions` |
| `Views/Sales/Details.cshtml` **(C5)** | `SIGID.Web.Extensions` |
| `Views/Sales/NotFound.cshtml` **(C5)** | — |
| `Views/SalesAnalysis/Index.cshtml` **(S4)** **(Opt)** | `SIGID.Application.DTOs.Demand`, `SIGID.Web.Extensions` |
| `Views/Shared/Components/AlertBadge/Default.cshtml` **(C5)** | — |
| `Views/Shared/Error.cshtml` | — |
| `Views/Shared/_ActiveChip.cshtml` | — |
| `Views/Shared/_AlertTypeChip.cshtml` **(S5)** **(C5)** | `SIGID.Application.DTOs.Inventory` |
| `Views/Shared/_AuthLayout.cshtml` | — |
| `Views/Shared/_DataSourceNotice.cshtml` **(S4)** | `SIGID.Application.DTOs.Demand` |
| `Views/Shared/_DataSourceSelect.cshtml` **(S4)** | `SIGID.Application.DTOs.Demand` |
| `Views/Shared/_DemandChart.cshtml` **(S4)** **(S5)** | `System.Globalization`, `SIGID.Web.Extensions` |
| `Views/Shared/_DemandProductSelect.cshtml` **(S4)** | — |
| `Views/Shared/_Icons.cshtml` **(S4)** **(S5)** | — |
| `Views/Shared/_Layout.cshtml` **(S4)** **(S5)** **(C5)** **(IV)** | — |
| `Views/Shared/_MovementTable.cshtml` | — |
| `Views/Shared/_Pager.cshtml` **(Opt)** | `SIGID.Web.Extensions` |
| `Views/Shared/_RecommendationTypeChip.cshtml` **(S5)** | `SIGID.Application.DTOs.Replenishment` |
| `Views/Shared/_SearchBar.cshtml` **(S5)** | — |
| `Views/Shared/_SearchEmpty.cshtml` **(S5)** | — |
| `Views/Shared/_StockChip.cshtml` **(C5)** | — |
| `Views/Shared/_StockLevelChip.cshtml` **(S5)** **(C5)** | — |
| `Views/Shared/_StockMeter.cshtml` **(C5)** | — |
| `Views/Shared/_TrainingPeriodFields.cshtml` **(Opt)** | `SIGID.Application.DTOs.Demand`, `SIGID.Web.Extensions` |
| `Views/Suppliers/Create.cshtml` | — |
| `Views/Suppliers/Delete.cshtml` | — |
| `Views/Suppliers/Edit.cshtml` | — |
| `Views/Suppliers/Index.cshtml` **(S5)** | — |
| `Views/Suppliers/_SupplierForm.cshtml` | — |
| `Views/SyntheticData/Index.cshtml` **(S4)** | `SIGID.Domain.Enums`, `SIGID.Web.Extensions` |
| `Views/_ViewImports.cshtml` **(S5)** | `SIGID.Web`, `SIGID.Web.ViewModels`, `SIGID.Web.Extensions`, `SIGID.Application.DTOs`, `SIGID.Domain.Enums` |
| `Views/_ViewStart.cshtml` | — |

## wwwroot

- `css/site.css`: estilos de SIGID. En el Sprint 4, la optimización y el Sprint 5 solo se agregaron clases nuevas al final del archivo (gráfico, indicadores, paginación, buscadores, alertas, reposición y reportes); las existentes no cambiaron. En las correcciones se agregaron al final los colores naranja y amarillo de los estados, el número de alertas del menú, la tarjeta de bienvenida compacta y los refinamientos visuales (indicador azul del menú, acentos de los indicadores, contraste, barras de desplazamiento discretas y movimiento reducido). **(S4)** **(Opt)** **(S5)** **(C5)**
- Identidad visual **(IV)**: en `site.css` se reemplazaron las reglas del logo temporal (`.brand`) y del inicio de sesión (`.auth-*`) y se agregaron `--color-brand` y `--color-brand-deep`, tomados del logo oficial. `img/brand/` contiene los tres logos oficiales sin fondo: completo (login), intermedio (menú lateral) y símbolo (encabezado móvil y menú estrecho). Detalle en `docs/brand/README.md`.
- `js/site.js`: comportamientos simples de la interfaz. En la optimización se agregó mostrar u ocultar las fechas del historial personalizado; el cierre de avisos ya existía y se reutiliza. En las correcciones del Sprint 5 se agregó conservar el desplazamiento al aplicar los filtros del Dashboard (`data-keep-scroll`, con `sessionStorage`, solo en la misma ruta y por 60 segundos). **(Opt)** **(C5)**
- No se usan bibliotecas JavaScript ni CSS externas: los gráficos se dibujan con SVG desde el servidor.
