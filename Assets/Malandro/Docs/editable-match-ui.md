# UI editable del combate (prefabs)

**Regla permanente:** todo elemento visual (marcos, retratos, puntajes, burbujas, flechas, banners, VFX, anclas, paneles, fondos, casillas de ítems, montones) es un **objeto de escena/prefab** con `RectTransform` editable en el Inspector.  
`MalandroMatchView` **solo referencia y activa/anima**. No instancia ni reposiciona HUD al dar Play (excepción: cartas desde `HandCard`/`TableCard` + vuelos efímeros).

## Fuente de verdad y cómo guardar

1. **Origen único:** `Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab`
2. **Flujo recomendado:**
   - Abre el **prefab** (doble clic) → mueve `Powerup 0/1`, asientos, `Pile Us/Them`, etc. → **Ctrl+S** (guarda el asset).
   - Si editas la **instancia** en `MalandroMatch.unity`: en el Inspector del objeto modificado usa **Overrides → Apply All** (o Apply de esa propiedad) para volcar al prefab; luego guarda la escena.
3. **No edites solo en Play:** esos cambios no persisten.
4. La escena debe tener pocos overrides (p. ej. stretch del root). Las posiciones de HUD deben vivir en el **prefab**.

## Menús (qué es seguro)

| Menú | Efecto sobre posiciones |
|------|-------------------------|
| **Build Editable Match Prefabs** | Si el prefab **ya existe**: crea nodos **faltantes** solamente; **no mueve** Powerups, Piles, asientos ni scores. **No reinstancia** la escena. |
| **Ensure Seat Chrome Editable** | Crea Back/Light/Arrow/Think si faltan. **No** llama Reset layout. **No** mueve existentes. |
| **Ensure Card Piles Editable** | Crea `Pile Us` / `Pile Them` si faltan; **no** mueve existentes. |
| **Ensure Damage Feedback Editable** | Crea badge −N, Hit Callout Us/Them y Chromatic Overlay si faltan; **no** mueve scores existentes. Ajustes en `DamageFeedbackSettings`. |
| **Reset layout to GM defaults** | **Destructivo y explícito** (diálogo): reescribe asientos/puntajes en el **prefab** a coords GM. No mueve Powerups/Piles. **No** reinstancia la escena. |
| **Create Playable Match Scene** | Setup inicial; no uses para retocar layout. |

No hay `InitializeOnLoad` / postprocessors que muevan UI al abrir o compilar.

## Dónde editar cada pieza

| Pieza | Objeto en `MatchCanvas` | Notas |
|-------|-------------------------|--------|
| Fondo / mesa | `Arena Floor`, `Arena Table` | Full-bleed |
| Puntaje nosotros | `Score Us` → `Score square` → `HP number` | |
| Puntaje rivales | `Score Them` → `Score square` → `HP number` | |
| Cartón (ancla legacy) | `Carton anchor` dentro de cada Score | |
| **Casillas de ítems (azul)** | **`Powerup 0`**, **`Powerup 1`** | Junto al compañero; **no** son hijos de Seat Partner |
| **Montón nosotros** | **`Pile Us`** (Frame + Landing Anchor + Stack Root; Count oculto) | Marco ≈ **268×266** (GM half). Ajusta `RectTransform.sizeDelta` en el prefab |
| **Montón rivales** | **`Pile Them`** | Idem. `MatchLayoutSettings.PileFrameSize` = default para builders |
| Compañero (retrato) | `Seat Partner` | |
| Compañero brick | `Seat Partner Back` | |
| Compañero **marco color** | `Seat Partner` → `Light` | `ch_friend_l` azul |
| Compañero flecha / "..." | `Arrow` / `Think` | Enable en runtime |
| Rival A / B | `Seat RivalA/B` + Back + Light/Arrow/Think | |
| Mesa 3×3 | `Playable 3x3` / `Slot 0..8` | |
| Mano | `Hand cards`, `Hold Slot Marker` | |
| Throw origins | `Throw Origin*` bajo asientos / mano | |
| Vuelos de cartas | `Card flights` | Contenedor; vuelos individuales sí se crean en Play |
| FX / banners | `FX Overlay` → `Banner BG/Portrait/Frame/Label`, `VFX Caida`, `Limpia Root` | |
| Cursor | `Cursor` | |
| Timing | `MatchLayoutSettings` | No mueve asientos en Play |

## Qué hace / no hace el runtime

- **Sí:** sprites, enable Arrow/Think, HP, cartas, vuelos/FX, apilado de dorsos en montones.
- **No:** escribir `anchoredPosition` de Powerups, Piles, asientos ni scores.

Validación: `EditableMatchUiRulesTests`, `MatchUiPersistenceRulesTests`, `MatchCanvasPrefabEditableTests`, `CardFlipMathTests`, `CardPileMathTests`.
