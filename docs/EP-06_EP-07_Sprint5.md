# Sprint 5 — EP-06 (alertas y reposición) y EP-07 (dashboard y reportes)

Documento técnico de las reglas, fórmulas y limitaciones del Sprint 5 (TASK 22.10, 23.2, 24.2, 24.13, 25.2, 26.2, 27.2 y 27.14).
Todo se calcula al consultar con los datos de SQL Server: no hay tablas de alertas ni de recomendaciones, ni procesos programados.
Ninguna consulta modifica existencias, ventas, movimientos ni niveles mínimos, y nada genera compras u órdenes.

## 1. Nivel mínimo de existencias (HU-22)

| Campo | Tipo | Regla |
|---|---|---|
| `Product.MinimumStock` | `int` (ya existía desde la HU-05) | 0 a 1.000.000, en la unidad de medida del producto, menor o igual a `MaximumStock` (restricciones `CK_Products_MinimumStock` y `CK_Products_MaximumStock`). |
| `Product.IsMinimumStockConfigured` | `bit`, nuevo | `true` cuando el administrador estableció el mínimo expresamente. |

- **Migración `Sprint5MinimumStockAlerts`** (incremental): agrega la columna con valor `0` y luego ejecuta `UPDATE Products SET IsMinimumStockConfigured = 1 WHERE MinimumStock > 0`. Los productos con mínimo mayor que cero se registraron con ese valor en el formulario; los que tienen 0 quedan **pendientes de configurar** hasta que se confirme el valor. No cambia existencias, movimientos, ventas ni relaciones.
- **Configuración**: en `Productos → detalle (ícono de ojo)` se guarda solo el mínimo (`IProductService.UpdateMinimumStockAsync` → `IProductRepository.UpdateMinimumStockAsync`). Al crear o editar un producto desde su formulario, el mínimo también queda configurado.
- **Validaciones**: producto obligatorio y existente; valor obligatorio, numérico, entero, no negativo, ≤ 1.000.000 y ≤ stock máximo. Si falla el guardado, la base no confirma el cambio y se conserva el valor anterior.
- **Unidades**: SIGID guarda todas las existencias como enteros (`CurrentStock` es `int`), también en KG, LT o M. Por eso el mínimo siempre es entero; el mensaje cambia según la unidad (UND, CAJA, PAQ y DOC se cuentan por piezas; KG, G, LT, ML y M se miden). Regla en `UnitOfMeasureRules`.
- **Consulta para HU-23/24** (TASK 22.10): `IProductRepository.GetStockLevelsAsync` y `GetStockLevelAsync` devuelven existencias, mínimo, unidad, estado activo y si el mínimo está configurado, en una sola consulta (`ProductStockLevelDto`).

## 2. Clasificación y alertas (HU-23)

Regla única en el dominio: `StockRules.Classify` (`SIGID.Domain/Rules/StockRules.cs`). La usan `Product.GetStockStatus()`, `StockLevelRules` (Application), alertas, recomendaciones, dashboard, productos y el número del menú. El margen de 3 unidades está definido **una sola vez** en `StockRules.NearMinimumMargin`.

Con S = existencias actuales y M = nivel mínimo:

| Condición | Estado | Color | Alerta |
|---|---|---|---|
| S < 0 o M < 0 | Datos inválidos | gris | ninguna |
| S = 0 | **Agotado** | rojo | Agotado (prioridad 1) |
| S > 0 y mínimo sin configurar | Mínimo pendiente | gris | ninguna (no se usan umbrales desconocidos) |
| 0 < S ≤ M | **Existencias bajas** | naranja | Existencias bajas (prioridad 2) |
| M < S ≤ M + 3 | **Próximo al mínimo** | amarillo | Próximo al mínimo (prioridad 3) |
| S > M + 3 | **Sin alerta** | verde | ninguna |

- Ejemplo con M = 5: S = 0 agotado; 1 a 5 existencias bajas; 6 a 8 próximo al mínimo; 9 o más sin alerta (pruebas `ProductStockStatusTests` y `MinimumStockTests`).
- Las existencias de SIGID son enteras, por eso «3 unidades» se aplica igual en UND, FUNDA, PAQ o KG.
- Un producto agotado sin mínimo configurado sigue siendo agotado: esa condición no depende del umbral. Con S > 0 y mínimo pendiente se muestra en gris y no se clasifica.
- Con mínimo 0 configurado: S = 0 agotado, 1 a 3 próximo al mínimo, 4 o más sin alerta; nunca es «existencias bajas».
- Cada producto tiene como máximo una alerta (sin duplicados). Los indicadores cuentan productos **activos**; «Productos con alertas» = agotados + bajas + próximos al mínimo.
- **Orden**: rojo, naranja y amarillo; dentro de cada grupo, de menor a mayor diferencia entre existencias y mínimo (S − M); empates por nombre y código.
- **Filtros**: todos, solo agotados, solo existencias bajas y solo próximos al mínimo, combinables con la búsqueda e «Incluir inactivos».
- **Número del menú (corrección 03)**: `AlertBadgeViewComponent` muestra junto a «Alertas» el total de productos activos con alerta, con el mismo servicio. En Alertas y Dashboard reutiliza el total ya calculado (sin otra consulta); en las demás pantallas hace una consulta. Se oculta con 0, muestra «99+» desde 100, tiene nombre accesible y si falla no se muestra (no bloquea la navegación).
- **Inactivos**: no se incluyen por defecto. Con «Incluir inactivos» aparecen marcados y no suman a los indicadores.
- **Actualización**: como se calculan al consultar, reflejan al instante entradas, salidas, ventas, cambios de mínimo y activación.
- Si la consulta falla se muestra un error, no indicadores en cero.

## 3. Recomendaciones de reposición (HU-24)

```
Cantidad objetivo    = Demanda estimada del horizonte + Nivel mínimo
Cantidad recomendada = Máximo(0, Cantidad objetivo − Existencias actuales)
```

- **Cantidad objetivo**: lo que convendría tener para cubrir la demanda estimada de los próximos *N* días y terminar el período conservando el mínimo.
- **Demanda estimada**: suma de los días que pronostica `IDemandForecastService` (SSA de la EP-05) para el mismo producto, origen de datos y horizonte, entrenando con los últimos 12 meses. No hay un segundo modelo.
- **Horizonte**: de 1 a 60 días (los mismos límites que la predicción). Por defecto 14.
- **Redondeo**: la demanda se toma con 2 decimales (la precisión del pronóstico) y la cantidad positiva se redondea **hacia arriba** a la unidad entera siguiente, porque SIGID registra existencias enteras. Ejemplo: demanda 16,37 + mínimo 5 − existencias 8 = 13,37 → **14**. La calculadora (`ReplenishmentCalculator`) admite dos decimales para unidades fraccionables, pero hoy no se usa porque el inventario es entero.
- **Ejemplo de la historia**: existencias 8, mínimo 5, demanda 20 → objetivo 25 → recomendado **17** (prueba `KnownExample_Stock8_Minimum5_Demand20_Recommends17`).
- **Agotados**: se cubre toda la demanda más el mínimo. **Existencias bajas**: se descuentan las unidades disponibles. **Sin alerta**: puede recomendarse reponer si la demanda futura supera las existencias («por demanda futura»).
- **Tipos de recomendación**:
  - *Con demanda estimada* (predictiva).
  - *No predictivo*: la predicción no está disponible (sin historial, historial insuficiente, error o valores inválidos); solo se informa lo que falta para recuperar el mínimo y se explica el motivo. No se inventa demanda.
  - *No disponible*: producto inactivo, mínimo pendiente de configurar, datos inválidos o error del producto.
- **Validez de la predicción**: debe ser exitosa, del mismo producto, origen y horizonte, con tantos días como el horizonte, sin NaN, infinitos ni negativos y con fechas futuras.
- **Precisión**: si el historial alcanza (estado de la HU-21), la consulta de un producto muestra MAE, RMSE y WAPE del último período evaluado como referencia; si no alcanza, se indica que la precisión no se pudo evaluar. Las métricas no garantizan la demanda futura.
- **Datos de prueba**: con el origen «Datos de prueba» se muestra el aviso de que no representan ventas reales. Los orígenes nunca se mezclan.
- **Varios productos (corrección 04B)**: se analizan todos los productos activos con el mismo horizonte, pero el listado muestra **solo cantidades recomendadas mayores que cero**, incluidos productos sin alerta cuya demanda futura supera las existencias. Orden: agotados, existencias bajas, próximos al mínimo y sin alerta; dentro de cada grupo, la mayor cantidad primero. Los indicadores informan productos analizados, cuántos requieren reposición (con demanda estimada y no predictivos), cuántos no necesitan reponer (cero, no se listan) y cuántos **no se pudieron evaluar**. «No disponible» no se cuenta como cero: esos productos aparecen en un panel aparte con el motivo. Si ninguna cantidad es positiva se muestra «Ningún producto necesita reposición para este horizonte».
- **Un producto**: la consulta individual sí muestra el resultado cero, con el mensaje «no necesita reposición para los próximos N días».
- **Supuestos y límites**: no incluye tiempos de entrega, pedidos pendientes, costos ni precios (SIGID no los registra). Es una sugerencia de planificación, no una orden de compra. Las recomendaciones no se guardan: se recalculan en cada consulta con las existencias de ese momento.

## 4. Indicadores del dashboard (HU-25)

| Indicador | Alcance | Regla |
|---|---|---|
| Total, activos e inactivos | Global | Conteo de productos; activos + inactivos = total. |
| Existencias disponibles | Global | Suma de `CurrentStock` de los activos **por unidad de medida** (no se suman UND con FUNDA o KG). |
| Sin alerta, próximos al mínimo, existencias bajas, agotados y mínimo pendiente | Global | Regla única `StockRules`, solo productos activos. La barra y la leyenda usan los cuatro colores; los pendientes van en gris. La suma es igual a los productos activos. |
| Ventas registradas | Período | Ventas con fecha en el período; cada venta una vez aunque tenga varios productos. |
| Unidades vendidas | Período | Suma de los detalles por unidad de medida. |
| Productos más vendidos | Período | Por cantidad, comparando solo productos con la misma unidad. |
| Entradas y salidas | Período | Número de movimientos de cada tipo; se indica cuántas salidas generaron las ventas. |

- **Período inicial**: los últimos 30 días incluido hoy, indicado en pantalla. Las fechas incluyen el día completo (`fecha < fin + 1 día`). Máximo 3 años. Una fecha inválida muestra un mensaje y los indicadores globales siguen visibles.
- **Datos de prueba**: los indicadores y reportes usan solo las tablas de ventas reales; los datos sintéticos están en tablas separadas y no se leen.
- **Importe vendido**: SIGID no registra precios ni importes (las ventas solo tienen productos y cantidades). Por decisión del equipo no se agregaron precios; el dashboard y los reportes muestran número de ventas y unidades, y lo indican.

## 5. Reportes por períodos (HU-26)

- **Único módulo de historial (corrección 05A)**: «Historial» de inventario y «Historial de ventas» se quitaron del menú. `/Inventory/History` y `/Sales` redirigen a `/Reports` conservando producto, tipo, fechas y página (`from`/`to` pasan a `startDate`/`endDate`). Sin fechas se usa el período inicial del reporte (últimos 30 días). El registro, el detalle de la venta y los filtros siguen disponibles.
- **Filtro por producto en ventas (corrección 05B)**: «Todos los productos» o un producto, combinable con fechas y agrupación. Con un producto: se cuentan las ventas que lo incluyen (cada una una vez); las unidades, los más vendidos y las ventas por período consideran solo ese producto; el listado muestra la venta completa y la columna «Unidades del producto» solo sus unidades. Los productos inactivos conservan su historial. El filtro se conserva al paginar, al cambiar de pestaña y al volver del detalle (`returnUrl` local; una URL externa se ignora).
- **Reporte de ventas**: período, número de ventas, unidades por unidad de medida, ventas por día, semana (desde el lunes) o mes en serie continua (los períodos sin ventas aparecen con 0, recortados al período), productos más vendidos por unidad y el listado de ventas (más recientes primero, 50 por página) con acceso al detalle. El listado reutiliza el historial de ventas de la HU-16.
- **Reporte de movimientos**: número de movimientos, entradas y salidas (y salidas por ventas), unidades que entraron y salieron por producto en su unidad, y el listado de movimientos (reutiliza el historial de la EP-03) con filtro por producto (también inactivos) y tipo.
- Los totales salen de las mismas consultas que usa el dashboard (`ISaleRepository.CountInPeriodAsync`, `GetSoldQuantitiesByProductAsync`, `IInventoryMovementRepository.CountByTypeAsync`), por eso coinciden con la HU-25 para el mismo período.
- Las agregaciones se hacen en la base de datos (`COUNT`, `SUM`, `GROUP BY`); el listado se pagina.

## 6. Dashboard predictivo (HU-27)

- **Gráfico**: producto, origen (reales o de prueba), historial (último mes a todo el historial) y horizonte (1 a 60). Muestra las ventas diarias registradas (los últimos 90 días del historial usado, de la misma serie diaria del análisis de la HU-18) y, a continuación, la demanda estimada por SSA con línea discontinua, rango estimado y la marca «Inicio del pronóstico». Ambas series son diarias.
- Si la predicción no está disponible se dibuja solo el historial y se explica el motivo; no se dibuja ninguna serie futura.
- Con predicción válida se muestran la demanda total, el promedio diario, el período pronosticado (desde mañana) y el historial usado. Si el historial alcanza, MAE, RMSE y WAPE como información complementaria; si no, se avisa que la precisión no pudo evaluarse.
- **Alertas**: el panel «Requieren reposición» usa las alertas de la HU-23 (rojo, naranja, amarillo) y enlaza a Alertas.
- **Bienvenida (corrección 01)**: el Dashboard es la pantalla de inicio. `/`, `/Home`, el logo y el inicio de sesión llevan a él; arriba muestra una tarjeta compacta «Bienvenido a SIGID» con «Ver productos» y «Consultar predicciones».
- **Desplazamiento (corrección 02)**: los formularios del Dashboard marcados con `data-keep-scroll` guardan la posición en `sessionStorage` al enviarse; la página siguiente la restaura solo si es la misma ruta y han pasado menos de 60 segundos, ajustada al alto de la página (también el menú lateral). Una visita independiente empieza arriba.
- **Reposición sugerida**: recomendaciones de la HU-24 para los productos con alerta prioritarios y el producto del gráfico, con el mismo origen y horizonte. La predicción del gráfico se reutiliza si usa el mismo historial (12 meses), para no entrenar dos veces.
- Cada sección maneja sus errores: si falla la predicción o las recomendaciones, los indicadores generales siguen visibles.
- **Formato**: las estimaciones se muestran con «≈» y enteras en unidades indivisibles (el promedio diario con un decimal); la cantidad recomendada ya viene redondeada hacia arriba. El redondeo es solo visual (`QuantityFormat`); los cálculos usan los valores exactos.

## 7. Cómo consultar y probar

0. Las correcciones del Sprint 5 están detalladas en `SIGID_Sprint5_Correcciones_Resumen.md` y su matriz.
1. `Productos → ícono de ojo`: ver existencias y mínimo, guardar un mínimo (probar 0, -1, 2,5, texto y un valor mayor que el stock máximo).
2. `Reposición y reportes → Alertas`: revisar indicadores, filtros, búsqueda e «Incluir inactivos». Registrar una entrada, una salida o una venta y volver a consultar.
3. `Alertas → ícono de reposición` o `Reposición`: un producto con ventas, uno sin ventas y «Todos los productos activos». Cambiar el horizonte y el origen.
4. `Dashboard`: cambiar el período; elegir un producto en «Demanda prevista».
5. `Reportes`: ventas por día, semana y mes, con y sin producto; abrir una venta y volver; movimientos por tipo y producto; comparar con el dashboard.
6. `dotnet test`: pruebas de las reglas, la fórmula, los servicios y las consultas.

## 8. Limitaciones

- SIGID no registra precios: no hay importes de ventas.
- Las existencias son enteras en todas las unidades; las recomendaciones también.
- SSA estima con base en el historial; en productos esporádicos puede estimar valores cercanos a 0. La recomendación lo indica y no fuerza números.
- Con datos de prueba las recomendaciones y gráficos sirven para demostrar el funcionamiento, no para decidir compras.
- La consulta de todos los productos entrena un modelo por producto (unos 20 ms cada uno); con muchos productos puede tardar algunos segundos.
- Las pruebas automáticas y funcionales se ejecutaron con SQLite en memoria; falta repetirlas en SQL Server con los datos reales.
