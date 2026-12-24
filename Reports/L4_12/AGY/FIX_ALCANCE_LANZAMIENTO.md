# FIX_ALCANCE_LANZAMIENTO

## H-02 · Chef VS Chef

ChefVsChefController.CanPlaytestVs evalúa Application.isEditor || Debug.isDebugBuild. El controlador impide activar QaPlaytestUnlockEnabled fuera de esos entornos. PhoneUIController.Multijugador muestra «Próximamente» sin crear el botón en producción. MultiplayerLobbyUI también oculta el interruptor de QA. Se conservaron la arena y el aislamiento sandbox.

## H-03 · Continuar

SaveManager.GetTargetGameplayScene limita los destinos a 02_Restaurant y 03_Prologue. Las partidas iniciadas en 05_Vicuna o 04_ShopInterior vuelven a la puerta interior incluso con ciudad abierta o sin marca de prólogo completado. Para partidas nuevas o con prólogo pendiente se usa 03_Prologue si está disponible. El resto vuelve a 02_Restaurant. 01_MainMenu sigue como menú de infraestructura. La selección no reescribe el guardado.

## H-04 · Configuración para el dueño

CityAccessConfig carga Resources.Load<CityAccessConfig>("Config/CityAccessConfig"). No existe el archivo en la ruta prevista. El valor por defecto es Bloqueada. Para fijarlo explícitamente, en Unity abrir Assets/_Projet/Resources/Config, crear la carpeta si falta y elegir Create > Villa del Chef > Configuración de acceso a la ciudad. Guardar como CityAccessConfig.asset y seleccionar Bloqueada en Mode en el Inspector. No se creó el asset.

H-01 queda pendiente para el dueño. Deshabilitar 02_Restaurant_Plaza, 04_ShopInterior y 05_Vicuna en la lista de compilación y conservar 00_Boot, 01_MainMenu, 02_Restaurant y 03_Prologue. La lista de reanudación no excluye escenas del paquete.

## Verificación

Se revisaron con rg las referencias de Multijugador, ChefVsChef, SaveManager, CityAccess y R37. Se actualizaron CiudadBloqueadaEditModeTests y SceneSplitR1EditModeTests para ciudad abierta. PolishedWorldMultiplayerMapTests conserva el desbloqueo en editor. AlcanceLanzamientoEditModeTests cubre el interruptor y siete casos de reanudación con MockSaveManager inactivo.

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android registraron 0 errores cada uno. Las pruebas EditMode se compilaron y quedan sin ejecutar porque no se abrió Unity.
