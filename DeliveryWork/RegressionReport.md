# Corrección de interfaz, créditos y legibilidad

Entrega actual: Deliveries/E-Quip-Ted-Submission-Fixed.zip. Sustituye al ZIP anterior, que no debe usarse para entregar.
Rama: Juan/feat/tuesday-polish. HEAD observado: 31b1735. Sin commit ni operaciones de cambio de rama.

## Evidencia y corrección

Los botones del HUD estaban bajo un CanvasScaler ConstantPixelSize. En la ventana de prueba de 762x429 sus centros eran (-437,-383), (-437,-433) y (-437,-483): fuera de pantalla y sin resultados de raycast. Se configuró ScaleWithScreenSize, referencia 1920x1080 y match 0.5. Los centros pasan a (56,78), (56,58) y (56,38); los raycasts alcanzan BatButton y los botones Bark/Duck.

El menú de créditos había sustituido los seis colaboradores anteriores. Se añadieron encabezado y entradas del equipo anterior al ScriptableObject, con valores nuevos vacíos por defecto, y se conservan todos los miembros actuales, incluido El. Nombres y roles históricos recuperados de TitleScreen en el commit padre de 31b1735.

La fuente Kids Sketchy fue sustituida por LiberationSans en los menús y textos afectados. El título se ajustó a 130 y créditos a 28 para que la lista completa entre sin truncarse. Los prompts del HUD muestran una sola tecla por dispositivo; las alternativas completas permanecen en Settings. Los nombres de habilidad y sus teclas tienen áreas separadas.

## Archivos de producto cambiados en esta corrección

- Assets/Scenes/MainGame.unity: escalado adaptable del Canvas, fuente legible y disposición de nombres/prompts del HUD.
- Assets/Scenes/TitleScreen.unity: fuente legible, tamaño de título y créditos, texto actualizado con ambos equipos.
- Assets/Prefabs/UI/DialogueBox.prefab: fuente LiberationSans en el diálogo.
- Assets/Prefabs/Gameplay/BellCounter.prefab: fuente LiberationSans en el contador.
- Assets/Settings/Credits.asset: conserva miembros actuales y añade los seis colaboradores anteriores con sus roles.
- Assets/Scripts/UI/CreditsData.cs: sección opcional de colaboradores anteriores, valores por defecto vacíos.
- Assets/Scripts/UI/CreditsList.cs: presenta ambas secciones sin mezclar colaboradores con atribuciones de recursos.
- Assets/Scripts/UI/InputPromptLabel.cs: muestra una sola tecla en el HUD para evitar solapamientos.

Respaldos, capturas y auditoría están en DeliveryWork y no forman parte del ZIP. No se cambió la física ni la lógica de las tres habilidades. Se preservaron los cambios anteriores del proyecto.

## Validación

- Play Mode, después de terminar la introducción: raycasts en las posiciones de los botones y eventos IPointerClickHandler a través de ExecuteEvents.ExecuteHierarchy.
- Duck: pasa a agachado y vuelve a de pie en pulsaciones separadas por frames.
- Bat: IsFloating pasa a true después del evento de clic.
- Bark: aparece un BarkTimer después del evento de clic.
- Los prompts muestran Space, Enter y C; todas son teclas vinculadas. Settings conserva las alternativas.
- Captura hud-fixed.png confirma botones dentro de pantalla y etiquetas separadas.
- Créditos abiertos con el botón real del menú: los 12 colaboradores aparecen, LiberationSans asignada e isTextOverflowing=false; altura requerida 489.89 frente a 520 disponibles. Captura credits-fixed.png revisada.
- Consola sin errores durante las pruebas funcionales. Compilación final fuera de Play Mode: 0 errores, isCompiling=false.
- MainGame quedó guardada y fuera de Play Mode.
- ZIP corregido auditado: CRC, .meta, nombres de colaboradores, tres carpetas raíz y exclusión de herramientas/rutas de paquetes locales.

## Límites

Se probaron eventos de puntero dentro del sistema de UI de Unity; no se usó un ratón físico. No se validó mando físico ni una importación limpia del ZIP o un build. El diálogo inicial bloquea intencionalmente movimiento y teclas de habilidades hasta finalizar: Espacio/Enter avanza, mantener Escape salta la conversación. El control se recuperó tras finalizarla en la prueba. No se ha confirmado un fallo adicional en las teclas de las habilidades.

## Comprobación manual recomendada

Abrir MainGame, cerrar la introducción y pulsar por separado Duck, Bat y Bark en pantalla; comprobar también Espacio, Enter/F y C. Abrir créditos desde TitleScreen y comprobar nombres y legibilidad. Para entregar usar exclusivamente el ZIP terminado en -Fixed.

Modelo recomendado para la siguiente tarea: GPT-6, esfuerzo medio; alto solo si queda un fallo de estados.

Prompt para una sesión nueva, si Juan autoriza más trabajo:

> En C:/Unity/TEAM_6-Tuesday, verifica la rama actual (última observada Juan/feat/tuesday-polish) y HEAD (31b1735). Lee AGENTS.md y DeliveryWork/RegressionReport.md. Hay cambios locales de distintos turnos: consérvalos. La entrega actual es Deliveries/E-Quip-Ted-Submission-Fixed.zip; el ZIP anterior está sustituido. Verifica manualmente las tres habilidades después de cerrar el diálogo, los créditos completos y el menú de pausa. No hagas commit, push, cambios de rama, stash, reset, rebase ni clean. No edites terceros ni rediseñes el nivel. Mantén Anklebreaker fuera de cualquier nueva entrega y distingue compilación, pruebas de interfaz, pruebas con dispositivo físico e importación limpia.
