# Identidad visual de SIGID

## Archivos

| Archivo publicado (`src/SIGID.Web/wwwroot/img/brand/`) | Original (`docs/brand/originales/`) | Dónde se usa |
|---|---|---|
| `sigid-logo-completo.png` (466 × 432) | `LOGO COMPLETO.png` | Inicio de sesión |
| `sigid-logo-intermedio.png` (400 × 127) | `LOGO INTERMEDIO.png` | Menú lateral (escritorio y menú desplegable en móvil) |
| `sigid-simbolo.png` (120 × 106) | `LOGO RESPONSIVE.png` | Encabezado móvil y menú lateral cuando su ancho real es estrecho |

Los originales no se modificaron. Los archivos publicados se obtuvieron así:

1. Se quitó el fondo gris claro: la transparencia de cada píxel depende de cuánto se separa del gris de fondo, y el color se recupera sin mezclarlo con ese gris. No se redibujó ni se cambió el color de la marca.
2. Se recortaron los márgenes sobrantes.
3. El logo completo se conserva en su tamaño original (se muestra a 250 px o menos). El intermedio y el símbolo se redujeron a unas tres veces su tamaño en pantalla para que se vean nítidos.

No se usó compresión con paleta porque dejaba manchas en los azules.

## Reglas de uso

- Siempre con `object-fit: contain`, alto automático y los atributos `width` y `height` reales (evitan saltos al cargar).
- Fondo blanco o gris claro. Sobre fondos oscuros el borde del logo deja un halo claro muy fino; para usarlos sobre fondo oscuro conviene pedir una versión transparente original.
- El menú lateral cambia al símbolo con una consulta de contenedor (`@container`) sobre `.brand`, es decir, según el ancho real del menú y no según el ancho de la pantalla.
- El azul de la superficie de marca del login (`--color-brand`, `--color-brand-deep`) se tomó del logo oficial.
