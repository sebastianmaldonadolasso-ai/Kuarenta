# Malandro en Kuarenta (Fases A/B)

## Specs de verdad (solo lectura en GameMaker)

| Documento | Ruta |
|-----------|------|
| Reglas base | `C:\Users\Randi\Documents\ENGINE\MalandroV2\MalandroV2\docs\unity-port\00-base-gameplay-spec.md` |
| Input / controles | `C:\Users\Randi\Documents\ENGINE\MalandroV2\MalandroV2\docs\unity-port\01-input-and-controls.md` |
| Plan de migración | store del proyecto → `docs/malandrov2-plan-migracion.md` |

## Mapa de carpetas (convención del plan)

| Plan (`Assets/Scripts/...`) | Aquí |
|-----------------------------|------|
| `Match` (reglas puras) | `Assets/Malandro/Core/` |
| `App` (settings, i18n, flow) | `Assets/Malandro/App/` |
| `UI` (input + vista) | `Assets/Malandro/Presentation/` |

Arquitectura: `InputGate` → comandos → `MatchSimulation` → eventos → `MalandroMatchView`.

## Fase C — Presentación

Assets importados (solo lectura desde MalandroV2):

| Contenido | Ruta en Kuarenta |
|-----------|------------------|
| Cartas Aurora | `Assets/Arte/Barajas/Casa aurora` (Fases A/B) |
| Cursor | `Assets/Art/UI/Cursor` |
| Arena (piso/mesa) | `Assets/Art/Backgrounds/Partida` |
| Paneles personaje | `Assets/Art/Characters` |
| VFX caída/limpia + banners | `Assets/Art/VFX` |
| SFX básicos | `Assets/Audio/SFX` |

Biblioteca: `Assets/Resources/Malandro/MatchPresentationLibrary.asset`  
Menú: **Malandro > Build Match Presentation Library**.

## UI editable (prefabs)

Guía: [`editable-match-ui.md`](editable-match-ui.md).  
Menú: **Malandro > Build Editable Match Prefabs** (o **Create Playable Match Scene**, que también los genera).

## Cómo jugar el MVP

1. En Unity: **Malandro > Create Playable Match Scene** (art + presentation + prefabs editables).
2. Abrir `Assets/Scenes/MalandroMatch.unity` y pulsar Play.
3. Controles:
   - **Clic izquierdo** en carta de mano: juega (0 o 1 captura).
   - **Mantener izquierdo** y mover horizontalmente si hay 2+ capturas; soltar confirma.
   - **Clic derecho**: hold (una vez por reparto, con >1 carta).
   - **Escape**: pausa / reanudar. En pausa: toggle **Historial** (oculto por defecto; se guarda en Settings).
   - **Nueva partida**: reinicia el combate.

HUD (paridad GM): compañero a la izquierda; ambos rivales a la derecha (CPU1 arriba, CPU2 abajo); mano del jugador abajo/centro; vidas arriba.

## Tests

EditMode: `Assets/Tests/EditMode/Malandro/MatchRulesTests.cs`  
Window → General → Test Runner → EditMode → Run All.
