# UI editable del combate (prefabs)

**Regla permanente:** todo elemento visual (marcos, retratos, puntajes, burbujas, flechas, banners, VFX, anclas, paneles, fondos) es un **objeto de escena/prefab** con `RectTransform`, sprites y tamaños editables en el Inspector.  
`MalandroMatchView` **solo referencia y activa/anima**. No instancia ni reposiciona HUD al dar Play (excepción: cartas desde `HandCard`/`TableCard` prefab + vuelos efímeros).

## Menús

| Menú | Qué hace |
|------|----------|
| **Malandro > Build Editable Match Prefabs** | Regenera prefabs + cablea `MalandroMatch`. |
| **Malandro > Ensure Seat Chrome Editable** | Crea/cablea Back, Light, Arrow, Think en asientos si faltan. |
| **Malandro > Reset layout to GM defaults** | Aplica coords GM (1920×1080) a asientos/puntajes **solo en editor**. Play no las vuelve a aplicar. |
| **Malandro > Create Playable Match Scene** | Libraries + prefabs. |

Batch:

```text
Unity.exe -batchmode -projectPath <Kuarenta> -executeMethod Malandro.Editor.MatchPrefabBuilder.BuildAllBatch -quit -logFile -
```

## Dónde editar cada pieza

| Pieza | Objeto en `MatchCanvas` | Notas |
|-------|-------------------------|--------|
| Fondo / mesa | `Arena Floor`, `Arena Table` | Full-bleed |
| Puntaje nosotros | `Score Us` → `Score square` → `HP number` | Ajustar marco azul del score aquí |
| Puntaje rivales | `Score Them` → `Score square` → `HP number` | |
| Cartón (vuelo captura) | `Carton anchor` dentro de cada Score | |
| Compañero (retrato) | `Seat Partner` (Image) | Tamaño/posición del panel |
| Compañero brick | `Seat Partner Back` | Detrás del retrato (`ch_*_back`) |
| Compañero **marco color** | `Seat Partner` → `Light` | **`ch_friend_l` azul** — edita aquí el marco |
| Compañero flecha | `Seat Partner` → `Arrow` | Solo visible en turno (enable runtime) |
| Compañero "..." | `Seat Partner` → `Think` | Enable en pausa IA |
| Rival A / B | `Seat RivalA/B`, `… Back`, hijos `Light`/`Arrow`/`Think` | `Light` = marco naranja |
| Mesa 3×3 | `Playable 3x3` / `Slot 0..8` | |
| Mano | `Hand cards`, `Hold Slot Marker` | |
| Throw origins | `Throw Origin*` bajo asientos / mano | |
| Vuelos de cartas | `Card flights` | Contenedor; vuelos individuales sí se crean en Play |
| FX / banners | `FX Overlay` → `Banner BG/Portrait/Frame/Label`, `VFX Caida`, `Limpia Root` | |
| Montón nosotros | `Pile Us` (Frame + Landing Anchor + Stack Root + Count) | Dorsos apilados; menú **Ensure Card Piles Editable** |
| Montón rivales | `Pile Them` | Idem |
| Cursor | `Cursor` | |
| Timing / hover | `MatchLayoutSettings` asset | No mueve asientos en Play |

## Cómo ajustar el marco (feedback Randi)

1. Abre `Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab` (o la instancia en `MalandroMatch`).
2. Selecciona **`Seat Partner / Light`** (azul) o **`Seat RivalA|B / Light`** (naranja).
3. Mueve/escala el `RectTransform` y/o cambia el sprite. El brick está en `… Back` (hermano).
4. Guarda. Al dar Play **no** se sobrescribe.

Si el layout se desvió: **Malandro > Reset layout to GM defaults** (editor), luego retoca a mano.

## Qué hace / no hace el runtime

- **Sí:** sprites hold/normal, enable Arrow/Think, HP text, instanciar cartas, animar vuelos/FX ya cableados.
- **No:** `new GameObject` de asientos/marcos/scores; no escribe `anchoredPosition` de HUD.

Validación: tests `EditableMatchUiRulesTests`, `MatchCanvasPrefabEditableTests`.
