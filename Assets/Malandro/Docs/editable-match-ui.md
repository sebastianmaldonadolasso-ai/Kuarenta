# UI editable del combate (prefabs)

La UI base del combate **ya no se crea en runtime**. Vive en prefabs y en la escena `MalandroMatch`, editables desde Hierarchy/Inspector.

## Regenerar / cablear

| Menú | Qué hace |
|------|----------|
| **Malandro > Build Editable Match Prefabs** | Crea/actualiza prefabs + SO de layout y cablea `MalandroMatch`. |
| **Malandro > Create Playable Match Scene** | Construye art/presentation libraries y luego los prefabs editables. |

Batch (CI / headless):

```text
Unity.exe -batchmode -projectPath <Kuarenta> -executeMethod Malandro.Editor.MatchPrefabBuilder.BuildAllBatch -quit -logFile -
```

## Dónde está cada pieza

| Pieza | Ruta |
|-------|------|
| Ajustes (tamaños, hover, sombras, motion) | `Assets/Resources/Malandro/MatchLayoutSettings.asset` |
| Canvas HUD completo | `Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab` |
| Carta de mano (sombra, hold, LANZAR/MANTENER) | `Assets/Malandro/Prefabs/Combat/HandCard.prefab` |
| Carta de mesa | `Assets/Malandro/Prefabs/Combat/TableCard.prefab` |
| Escena cableada | `Assets/Scenes/MalandroMatch.unity` |

En la escena: `Malandro Match` → `MatchCanvas` (componente `MatchUiRefs`).  
`MalandroMatchView` solo tiene referencias serializadas: `ui`, `layout`, `handCardPrefab`, `tableCardPrefab`.

## Cómo editar

1. **HUD (puntajes, asientos, historial, pausa, feedback, powerups, cursor)**  
   Abre `MatchCanvas.prefab` o la instancia en escena. Mueve/escala nodos (`Score Us/Them`, `Seat Partner`, `Seat RivalA/B`, `History`, `Pause overlay`, `Cursor`). Los textos usan la fuente Bangers vía el builder; cámbiala en el componente `Text` si hace falta.

2. **Mesa 3×3 y fondo**  
   `Arena Floor` / `Arena Table` = sprites full-bleed.  
   `Playable 3x3` / `Slot 0..8` = anclas de casillas; reposiciónalas para mover la mesa jugable. El runtime coloca cartas **dentro** de esos slots.

3. **Mano / hold**  
   Contenedor `Hand cards`: ancla de la mano.  
   `Hold Slot Marker`: guía visual en editor (se oculta en Play). La posición runtime del hold sigue la fórmula de `MatchLayoutSettings` (`HoldSlotOffsetExtra`, `HoldSlotLiftGm`) para respetar el abanico dinámico.

4. **Cartas**  
   Edita `HandCard.prefab` (Face, Shadow, HoldGlow, HoldFront, banners).  
   Edita `TableCard.prefab` (Shadow + Face).  
   En Play, las cartas se **instancian** desde estos prefabs (contenido dinámico); no hace falta colocarlas a mano en la escena.

5. **Anclas de captura (cartón)**  
   Dentro de cada score panel: `Carton anchor`. Los vuelos de captura apuntan ahí.

6. **Constantes visuales / timing**  
   Abre `MatchLayoutSettings`: hover lift, márgenes hit, sombras, lerp de vuelo, delays de captura, pivotes de hold, etc. Los defaults son paridad GM actual.

7. **Asiento visual de mesa**  
   En `MatchLayoutSettings`:
   - `TablePlaceMode`: **FreeInBox** (default) = cualquier punto interior de la caja 3×3; **SlotWithJitter** = ancla al slot lógico ± jitter GM.
   - `TablePlaceAngleDeg` (±12.5° por defecto, rango útil 10–15), `TablePlaceMarginGm`, `TablePlaceAttempts` (elige el candidato más separado).
   - `TableJitterEnabled` / `TableJitterSeed` (0 = azar).
   La rejilla 3×3 de **reglas** no cambia. Apilado = orden de llegada (última encima). El vuelo llega a la pose final.

8. **Orígenes de lanzamiento**  
   En `MatchCanvas`: `Throw Origin Player` (mano), `Throw Origin` bajo Partner / RivalA / RivalB.  
   Mueve esos RectTransforms para cambiar de dónde salen las cartas de cada asiento.  
   Fallbacks y escala/ángulo inicial: `MatchLayoutSettings` (`FlightStartScale` 0.9, `FlightStartAngleDeg` ±10).

## Qué hace / no hace el runtime

- **Sí:** enlaza refs, asigna sprites/datos, instancia cartas de mano/mesa, dispara animaciones/FX/SFX.  
- **No:** construye el canvas HUD, slots, scores ni cursor desde código.

Si falta `MatchCanvas` al dar Play, verás el mensaje de feedback pidiendo **Build Editable Match Prefabs**.
