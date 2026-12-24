# Auditoría de Referencias de Escenas — m_Script y m_Sprite

**Proyecto:** Villa del Chef  
**Escenas auditadas:**
- `Assets/_Projet/Scenes/02_Restaurant.unity`
- `Assets/_Projet/Scenes/03_Prologue.unity`

**Informe generado por:** auditoría de referencia (lectura únicamente, sin modificación de archivos)

---

## Resumen Ejecutivo

| Referencia | GUIDs únicos revisados | Encontrados en meta | Faltantes en meta |
|---|---|---:|---:|
| `m_Script` (`.cs.meta`) | 68 | 53 | **15** |
| `m_Sprite` (`.png.meta`) | 65 | 65 | **0** |

**Resultado:** 15 GUIDs de `m_Script` no tienen un archivo `*.cs.meta` correspondiente en el proyecto (candidatos a componentes de script faltantes/perdidos). Todos los GUIDs de `m_Sprite` están correctamente asociados a un archivo `*.png.meta`.

---

## 1. m_Script — Referencias a Scripts

### 1.1 Estadísticas

- **GUIDs únicos extraídos:** 68
- **Encontrados en `Assets/**/*.cs.meta`:** 53
- **Sin archivo `.cs.meta` correspondiente:** 15

### 1.2 GUIDs de m_Script FALTANTES (sin `.cs.meta`)

Los siguientes 15 GUIDs aparecen como `m_Script` en las escenas pero no existe ningún `*.cs.meta` que los contenga. Para cada uno se indica el GameObject más cercano (`m_Name:`) y el número de línea donde ocurre la referencia `m_Script`.

#### GUID `0cd44c1031e13a943bb63640046fad76`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 2300 | *(vacío)* | 2284 |
| `03_Prologue.unity` | 1309 | *(vacío)* | 1293 |

#### GUID `1aa08ab6e0800fa44ae55d278d1423e3`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 3036 | CraftScroll | 3001 |
| `02_Restaurant.unity` | 7162 | VendorScroll | 7127 |
| `02_Restaurant.unity` | 10862 | QuestScroll | 10827 |
| `02_Restaurant.unity` | 15963 | InventoryScroll | 15928 |
| `02_Restaurant.unity` | 27469 | MarketScroll | 27434 |

#### GUID `3245ec927659c4140ac4f8d17403cc18`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 6366 | Content | 6332 |
| `02_Restaurant.unity` | 14144 | Content | 14110 |
| `02_Restaurant.unity` | 14252 | Content | 14218 |
| `02_Restaurant.unity` | 15384 | Content | 15350 |
| `02_Restaurant.unity` | 30135 | Content | 30101 |

#### GUID `3312d7739989d2b4e91e6319e9a96d76`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 10994 | Viewport | 10959 |
| `02_Restaurant.unity` | 16168 | Viewport | 16133 |
| `02_Restaurant.unity` | 18773 | Viewport | 18738 |

#### GUID `4e29b1a8efbd4b44bb3f3716e73f07ff`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 4117 | UnlockBtn | 4082 |
| `02_Restaurant.unity` | 9061 | CollectBtn | 9026 |
| `02_Restaurant.unity` | 10376 | QuestBtn | 10341 |
| `02_Restaurant.unity` | 11330 | CloseBtn | 11295 |
| `02_Restaurant.unity` | 13530 | RotateBtn | 13495 |
| `02_Restaurant.unity` | 14331 | CloseBtn | 14296 |
| `02_Restaurant.unity` | 15173 | ClaimBtn | 15138 |
| `02_Restaurant.unity` | 20410 | Btn_StaffMenu | 20375 |
| `02_Restaurant.unity` | 20605 | InvBtn | 20570 |
| `02_Restaurant.unity` | 21282 | MarketBtn | 21247 |
| `02_Restaurant.unity` | 23194 | Btn_OpenCloseRestaurant | 23159 |
| `02_Restaurant.unity` | 23651 | CloseBtn | 23616 |
| `02_Restaurant.unity` | 24928 | DoneBtn | 24893 |
| `02_Restaurant.unity` | 26202 | CloseBtn | 26167 |
| `02_Restaurant.unity` | 28081 | NextBtn | 28046 |
| `02_Restaurant.unity` | 28967 | CloseBtn | 28932 |
| `02_Restaurant.unity` | 29088 | CloseBtn | 29053 |
| `02_Restaurant.unity` | 30306 | CloseBtn | 30271 |
| `02_Restaurant.unity` | 31248 | SkipBtn | 31213 |
| `02_Restaurant.unity` | 32872 | SpeedUpBtn | 32837 |
| `02_Restaurant.unity` | 33178 | BuildBtn | 33143 |
| `03_Prologue.unity` | 1033 | NextBtn | 998 |
| `03_Prologue.unity` | 1994 | PrevBtn | 1959 |
| `03_Prologue.unity` | 2115 | BackBtn | 2080 |
| `03_Prologue.unity` | 3171 | EnterBtn | 3136 |
| `03_Prologue.unity` | 3292 | ConfirmBtn | 3257 |
| `03_Prologue.unity` | 3745 | ChooseBlackBtn | 3710 |
| `03_Prologue.unity` | 4118 | SubmitBtn | 4083 |
| `03_Prologue.unity` | 4587 | SelectBtn | 4552 |
| `03_Prologue.unity` | 5052 | ChooseWhiteBtn | 5017 |

#### GUID `4f231c4fb786f3946a6b90b886c48677`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 19154 | EventSystem | 19139 |
| `03_Prologue.unity` | 2215 | EventSystem | 2200 |

#### GUID `59f8146938fff824cb5fd77236b75775`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 6380 | *(vacío)* | 6367 |
| `02_Restaurant.unity` | 9830 | RecipeScroll | 9796 |
| `02_Restaurant.unity` | 14266 | *(vacío)* | 14253 |
| `02_Restaurant.unity` | 30149 | *(vacío)* | 30136 |

#### GUID `5f7201a12d95ffc409449d95f23cf332`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 1093 | Subtitle | 1059 |
| `02_Restaurant.unity` | 2144 | Title | 2110 |
| `02_Restaurant.unity` | 3134 | Title | 3100 |
| `02_Restaurant.unity` | 4267 | LevelReq | 4233 |
| `02_Restaurant.unity` | 5173 | *(vacío)* | 5159 |
| `02_Restaurant.unity` | 5252 | Dialogue | 5218 |
| `02_Restaurant.unity` | 5470 | Title | 5436 |
| `02_Restaurant.unity` | 6075 | Title | 6041 |
| `02_Restaurant.unity` | 7777 | *(vacío)* | 7763 |
| `02_Restaurant.unity` | 7887 | Timer | 7853 |
| `02_Restaurant.unity` | 8130 | NPCRole | 8096 |
| `02_Restaurant.unity` | 8315 | *(vacío)* | 8301 |
| `02_Restaurant.unity` | 8703 | *(vacío)* | 8689 |
| `02_Restaurant.unity` | 8841 | XPText | 8807 |
| `02_Restaurant.unity` | 10108 | Title | 10074 |
| `02_Restaurant.unity` | 10203 | *(vacío)* | 10189 |
| `02_Restaurant.unity` | 10618 | Reward | 10584 |
| `02_Restaurant.unity` | 11668 | RepText | 11634 |
| `02_Restaurant.unity` | 11822 | Instruction | 11788 |
| `02_Restaurant.unity` | 11917 | *(vacío)* | 11903 |
| `02_Restaurant.unity` | 12501 | Title | 12467 |
| `02_Restaurant.unity` | 12580 | Cost | 12546 |
| `02_Restaurant.unity` | 13741 | NPCName | 13707 |
| `02_Restaurant.unity` | 14065 | TimerText | 14031 |
| `02_Restaurant.unity` | 14922 | *(vacío)* | 14908 |
| `02_Restaurant.unity` | 16380 | EmptyMessage | 16346 |
| `02_Restaurant.unity` | 16567 | *(vacío)* | 16553 |
| `02_Restaurant.unity` | 17318 | LevelText | 17284 |
| `02_Restaurant.unity` | 17413 | *(vacío)* | 17399 |
| `02_Restaurant.unity` | 18490 | *(vacío)* | 18476 |
| `02_Restaurant.unity` | 18569 | SpeakerName | 18535 |
| `02_Restaurant.unity` | 20855 | CoinsText | 20821 |
| `02_Restaurant.unity` | 21201 | *(vacío)* | 21187 |
| `02_Restaurant.unity` | 21646 | *(vacío)* | 21632 |
| `02_Restaurant.unity` | 22242 | XPReward | 22208 |
| `02_Restaurant.unity` | 22664 | *(vacío)* | 22650 |
| `02_Restaurant.unity` | 22929 | *(vacío)* | 22915 |
| `02_Restaurant.unity` | 23329 | *(vacío)* | 23315 |
| `02_Restaurant.unity` | 23570 | *(vacío)* | 23556 |
| `02_Restaurant.unity` | 25251 | EmptyMessage | 25217 |
| `02_Restaurant.unity` | 25437 | Desc | 25403 |
| `02_Restaurant.unity` | 25831 | *(vacío)* | 25817 |
| `02_Restaurant.unity` | 25957 | *(vacío)* | 25943 |
| `02_Restaurant.unity` | 26337 | *(vacío)* | 26323 |
| `02_Restaurant.unity` | 26416 | ProductName | 26382 |
| `02_Restaurant.unity` | 26495 | LevelNum | 26461 |
| `02_Restaurant.unity` | 26674 | Desc | 26640 |
| `02_Restaurant.unity` | 29932 | *(vacío)* | 29918 |
| `02_Restaurant.unity` | 32462 | *(vacío)* | 32448 |
| `03_Prologue.unity` | 279 | Text | 245 |
| `03_Prologue.unity` | 358 | Title | 324 |
| `03_Prologue.unity` | 437 | Subtitle | 403 |
| `03_Prologue.unity` | 532 | *(vacío)* | 518 |
| `03_Prologue.unity` | 627 | *(vacío)* | 613 |
| `03_Prologue.unity` | 722 | *(vacío)* | 708 |
| `03_Prologue.unity` | 1152 | Prompt | 1118 |
| `03_Prologue.unity` | 1231 | CharLore | 1197 |
| `03_Prologue.unity` | 1413 | Story | 1379 |
| `03_Prologue.unity` | 1663 | Prompt | 1629 |
| `03_Prologue.unity` | 1821 | Subtitle | 1787 |
| `03_Prologue.unity` | 2380 | Title | 2346 |
| `03_Prologue.unity` | 2932 | Title | 2898 |
| `03_Prologue.unity` | 3411 | Title | 3377 |
| `03_Prologue.unity` | 3490 | Title | 3456 |
| `03_Prologue.unity` | 3585 | *(vacío)* | 3571 |
| `03_Prologue.unity` | 3664 | Placeholder | 3630 |
| `03_Prologue.unity` | 3942 | Title | 3908 |
| `03_Prologue.unity` | 4037 | *(vacío)* | 4023 |
| `03_Prologue.unity` | 4253 | *(vacío)* | 4239 |
| `03_Prologue.unity` | 4348 | *(vacío)* | 4334 |
| `03_Prologue.unity` | 4427 | Title | 4393 |
| `03_Prologue.unity` | 4506 | ErrorText | 4472 |
| `03_Prologue.unity` | 4706 | CharName | 4672 |
| `03_Prologue.unity` | 4801 | *(vacío)* | 4787 |
| `03_Prologue.unity` | 4896 | *(vacío)* | 4882 |

#### GUID `67db9e8f0e2ae9c40bc1e2b64352a6b4`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 8211 | XPSlider | 8174 |

#### GUID `76c392e42b5098c458856cdf6ecaaaa1`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 19174 | *(vacío)* | 19155 |
| `03_Prologue.unity` | 2235 | *(vacío)* | 2216 |

#### GUID `8a8695521f0d02e499659fee002a26c2`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 7042 | CatalogContainer | 7008 |
| `02_Restaurant.unity` | 14158 | *(vacío)* | 14145 |
| `02_Restaurant.unity` | 15398 | *(vacío)* | 15385 |

#### GUID `cfabb0440166ab443bba8876756fdfa9`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 5158 | Text | 5124 |
| `02_Restaurant.unity` | 7762 | Text | 7728 |
| `02_Restaurant.unity` | 8300 | Text | 8266 |
| `02_Restaurant.unity` | 8688 | Text | 8654 |
| `02_Restaurant.unity` | 10188 | Text | 10154 |
| `02_Restaurant.unity` | 11902 | Text | 11868 |
| `02_Restaurant.unity` | 14907 | Text | 14873 |
| `02_Restaurant.unity` | 16552 | Text | 16518 |
| `02_Restaurant.unity` | 17398 | Text | 17364 |
| `02_Restaurant.unity` | 18475 | Text | 18441 |
| `02_Restaurant.unity` | 21186 | Text | 21152 |
| `02_Restaurant.unity` | 21631 | Text | 21597 |
| `02_Restaurant.unity` | 22649 | Text | 22615 |
| `02_Restaurant.unity` | 22914 | Text | 22880 |
| `02_Restaurant.unity` | 23314 | Text | 23280 |
| `02_Restaurant.unity` | 23555 | Text | 23521 |
| `02_Restaurant.unity` | 25816 | Text | 25782 |
| `02_Restaurant.unity` | 25942 | Text | 25908 |
| `02_Restaurant.unity` | 26322 | Text | 26288 |
| `02_Restaurant.unity` | 29917 | Text | 29883 |
| `02_Restaurant.unity` | 32447 | Text | 32413 |
| `03_Prologue.unity` | 517 | Text | 483 |
| `03_Prologue.unity` | 612 | Text | 578 |
| `03_Prologue.unity` | 707 | Text | 673 |
| `03_Prologue.unity` | 3570 | Text | 3536 |
| `03_Prologue.unity` | 4022 | Text | 3988 |
| `03_Prologue.unity` | 4238 | Text | 4204 |
| `03_Prologue.unity` | 4333 | Text | 4299 |
| `03_Prologue.unity` | 4786 | Text | 4752 |
| `03_Prologue.unity` | 4881 | Text | 4847 |

#### GUID `d199490a83bb2b844b9695cbf13b01ef`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `03_Prologue.unity` | 2789 | InputField | 2753 |

#### GUID `dc42784cf147c0c48a680349fa168899`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 2283 | Canvas | 2268 |
| `03_Prologue.unity` | 1292 | Canvas | 1277 |

#### GUID `fe87c0e1cc204ed48ad3b37840f39efc`
| Escena | Línea m_Script | GameObject (`m_Name:`) | Línea m_Name |
|---|---:|---|---:|
| `02_Restaurant.unity` | 1194 | *(vacío)* | 1178 |
| `02_Restaurant.unity` | 1393 | ProgressBarBg | 1358 |
| `02_Restaurant.unity` | 1807 | *(vacío)* | 1782 |
| `02_Restaurant.unity` | 3846 | *(vacío)* | 3830 |
| `02_Restaurant.unity` | 4161 | *(vacío)* | 4118 |
| `02_Restaurant.unity` | 9105 | *(vacío)* | 9062 |
| `02_Restaurant.unity` | 10420 | *(vacío)* | 10377 |
| `02_Restaurant.unity` | 10697 | Avatar | 10663 |
| `02_Restaurant.unity` | 11008 | *(vacío)* | 10995 |
| `02_Restaurant.unity` | 11089 | TopBar | 11049 |
| `02_Restaurant.unity` | 11374 | *(vacío)* | 11331 |
| `02_Restaurant.unity` | 11747 | ProductIcon | 11713 |
| `02_Restaurant.unity` | 13574 | *(vacío)* | 13531 |
| `02_Restaurant.unity` | 13850 | *(vacío)* | 13829 |
| `02_Restaurant.unity` | 14375 | *(vacío)* | 14332 |
| `02_Restaurant.unity` | 15217 | *(vacío)* | 15174 |
| `02_Restaurant.unity` | 16091 | *(vacío)* | 16070 |
| `02_Restaurant.unity` | 16182 | *(vacío)* | 16169 |
| `02_Restaurant.unity` | 18787 | *(vacío)* | 18774 |
| `02_Restaurant.unity` | 18975 | *(vacío)* | 18959 |
| `02_Restaurant.unity` | 19504 | Fill | 19470 |
| `02_Restaurant.unity` | 19864 | Fill | 19830 |
| `02_Restaurant.unity` | 20454 | *(vacío)* | 20411 |
| `02_Restaurant.unity` | 20649 | *(vacío)* | 20606 |
| `02_Restaurant.unity` | 20956 | *(vacío)* | 20939 |
| `02_Restaurant.unity` | 21326 | *(vacío)* | 21283 |
| `02_Restaurant.unity` | 23008 | Background | 22974 |
| `02_Restaurant.unity` | 23238 | *(vacío)* | 23195 |
| `02_Restaurant.unity` | 23695 | *(vacío)* | 23652 |
| `02_Restaurant.unity` | 24851 | *(vacío)* | 24831 |
| `02_Restaurant.unity` | 24972 | *(vacío)* | 24929 |
| `02_Restaurant.unity` | 25362 | *(vacío)* | 25337 |
| `02_Restaurant.unity` | 26246 | *(vacío)* | 26203 |
| `02_Restaurant.unity` | 28125 | *(vacío)* | 28082 |
| `02_Restaurant.unity` | 28634 | Portrait | 28600 |
| `02_Restaurant.unity` | 28828 | *(vacío)* | 28812 |
| `02_Restaurant.unity` | 29011 | *(vacío)* | 28968 |
| `02_Restaurant.unity` | 29132 | *(vacío)* | 29089 |
| `02_Restaurant.unity` | 30350 | *(vacío)* | 30307 |
| `02_Restaurant.unity` | 31292 | *(vacío)* | 31249 |
| `02_Restaurant.unity` | 32916 | *(vacío)* | 32873 |
| `02_Restaurant.unity` | 33222 | *(vacío)* | 33179 |
| `03_Prologue.unity` | 171 | Card_ChefWhite | 134 |
| `03_Prologue.unity` | 802 | PreviewBox | 767 |
| `03_Prologue.unity` | 881 | Step3_ConfirmPanel | 843 |
| `03_Prologue.unity` | 956 | CharacterImage | 922 |
| `03_Prologue.unity` | 1077 | *(vacío)* | 1034 |
| `03_Prologue.unity` | 1588 | Step1_NameInputPanel | 1549 |
| `03_Prologue.unity` | 1746 | Step4_OutfitPanel | 1708 |
| `03_Prologue.unity` | 2038 | *(vacío)* | 1995 |
| `03_Prologue.unity` | 2159 | *(vacío)* | 2116 |
| `03_Prologue.unity` | 2305 | Step5_WelcomeStoryPanel | 2268 |
| `03_Prologue.unity` | 2711 | BackgroundShade | 2677 |
| `03_Prologue.unity` | 2857 | *(vacío)* | 2790 |
| `03_Prologue.unity` | 3011 | WhiteImg | 2977 |
| `03_Prologue.unity` | 3094 | Step2_CharacterSelectPanel | 3052 |
| `03_Prologue.unity` | 3215 | *(vacío)* | 3172 |
| `03_Prologue.unity` | 3336 | *(vacío)* | 3293 |
| `03_Prologue.unity` | 3789 | *(vacío)* | 3746 |
| `03_Prologue.unity` | 3867 | Card_ChefBlack | 3830 |
| `03_Prologue.unity` | 4162 | *(vacío)* | 4119 |
| `03_Prologue.unity` | 4631 | *(vacío)* | 4588 |
| `03_Prologue.unity` | 4975 | BlackImg | 4941 |
| `03_Prologue.unity` | 5096 | *(vacío)* | 5053 |

---

## 2. m_Sprite — Referencias a Sprites

### 2.1 Estadísticas

- **GUIDs únicos extraídos:** 65
- **Encontrados en `Assets/**/*.png.meta`:** 65 (100 %)
- **Sin archivo `.png.meta` correspondiente:** 0

### 2.2 Resultado

Todos los 65 GUIDs únicos de `m_Sprite` extraídos de ambas escenas tienen un archivo `*.png.meta` correspondiente en el proyecto. No se encontraron referencias huérfanas de sprite.

Ejemplo de verificación: `e06ebdb3d19d4c0fb3755abfefd50b26` → `border_restaurant_wall.png.meta`.

---

## 3. Conclusión y Recomendaciones

### Hallazgos principales

1. **15 GUIDs de `m_Script` no tienen script asociado.** Estos corresponden a componentes `MonoBehaviour` en las escenas cuyo archivo `.cs` (y su `.cs.meta`) falta del proyecto. En Unity, esto se manifiesta como componentes con el mensaje "MonoBehaviour missing" en el Inspector. Los GameObjects afectados incluyen principalmente elementos de UI (botones, scrolls, paneles, textos, canvases) y algunos sistemas (EventSystem, Canvas).

2. **0 GUIDs de `m_Sprite` faltantes.** Todas las referencias a sprites están correctamente resueltas.

### Acciones sugeridas

- Revisar los 15 GUIDs listados en la sección 1.2 para determinar si los scripts correspondientes fueron eliminados, renombrados o nunca se agregaron al proyecto.
- Para cada GameObject afectado, decidir si: (a) volver a crear el script faltante, (b) reasignar el componente a un script existente, o (c) eliminar el componente huérfano del GameObject.
- No se requiere acción sobre `m_Sprite` ya que todas las referencias son válidas.

---

**Nota:** Esta auditoría es de solo lectura. No se modificó ningún archivo de escena, script o asset durante este proceso.
