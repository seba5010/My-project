### Causa del Error
El error `MissingReferenceException` ocurre porque `QuestHUDTrackerUI.Instance` puede quedar apuntando a un objeto destruido durante la ejecución de los tests en modo edición. Esto puede suceder si un test anterior destruye el tracker con `DestroyImmediate` sin que corra `OnDestroy` en modo edición, dejando `Instance` apuntando a un objeto que ya no existe.

### Cambio Propuesto
Para solucionar este problema, debemos asegurarnos de que `Instance` no apunte a un objeto destruido. Esto se puede hacer comprobando si `Instance` es `null` antes de acceder a sus métodos.

#### Cambio en `QuestHUDTrackerUI.cs`
```diff
157:             comp.EnsureLayout();
158:             return comp;
159:         }
160: 
161:         public void EnsureLayout()
162:         {
163:             // El contenedor raíz cubre el HUD completo para anclar la tarjeta y el toast
164:             // en la esquina superior derecha (R14) sin quedar centrados.
165:             RectTransform rootRect = transform as RectTransform;
166:             if (rootRect != null)
167:             {
168:                 rootRect.anchorMin = Vector2.zero;
169:                 rootRect.anchorMax = Vector2.one;
170:                 rootRect.offsetMin = Vector2.zero;
171:                 rootRect.offsetMax = Vector2.zero;
172:             }
173:         }
174: 
175:         public void RefreshDisplay()
176:         {
177:             EnsureLayout();
178: 
179:             if (QuestManager.Instance == null)
180:             {
181:                 return;
182:             }
183: 
184:             // Resto del código...
```

#### Cambio en `PhoneUIController.Missions.cs`
```diff
581:                 AudioManager.Instance?.PlayButtonClick();
582:                 if (QuestHUDTrackerUI.Instance != null)
583:                 {
584:                     QuestHUDTrackerUI.Instance.RefreshDisplay();
585:                 }
586:                 ShowMissions();
587:             }, SageLight, 44f);
588:         }
589: 
590:         private void CreateMissionItemCard(ActiveQuest quest)
591:         {
592:             QuestSO data = quest.questData;
593:             bool canClaim = QuestManager.Instance != null && QuestManager.Instance.IsReadyToClaim(quest);
594:             // Reservar espacio para descripción, progreso, recompensa, fijación y botón Cobrar.
```

```diff
691:                     if (!manager.SetPinnedQuest(targetID)) return;
692:                     if (QuestHUDTrackerUI.Instance != null)
693:                     {
694:                         QuestHUDTrackerUI.Instance.RefreshDisplay();
695:                     }
696:                     ShowMissions();
697:                 }, SageLight, 42f);
698:             }
699: 
700:             // Botón Cobrar si está lista (entrega idempotente)
701:             if (canClaim)
702:             {
703:                 CreateSmallPillButton(card, "Cobrar", () =>
704:                 {
705:                     QuestManager manager = QuestManager.Instance;
706:                     if (manager == null || !manager.IsReadyToClaim(quest)) return;
707:                     manager.CompleteQuest(quest);
708:                     if (!quest.isCompleted) return;
709:                     AudioManager.Instance?.PlayCoin();
710:                     FloatingTextManager.Instance?.ShowGold(data.rewardCoins, Vector3.zero);
711:                     if (QuestHUDTrackerUI.Instance != null)
712:                     {
713:                         QuestHUDTrackerUI.Instance.RefreshDisplay();
714:                     }
715:                     ShowMissionRewardSummary(data, quest);
716:                 }, EmeraldGreen, 46f);
717:             }
718:         }
719:     }
```

### Otras Llamadas `Instance?.`
En las líneas mostradas, las otras llamadas `Instance?.` son:
- `QuestHUDTrackerUI.Instance?.RefreshDisplay();` en `PhoneUIController.Missions.cs` (líneas 582 y 694)
- `QuestHUDTrackerUI.Instance?.RefreshDisplay();` en `PhoneUIController.Missions.cs` (línea 713)

Estas llamadas ya están utilizando el operador `?.` de forma correcta, por lo que no requieren cambios adicionales.

---
qwen2.5-coder:14b · 709 s · prompt 5116 tokens · salida 1089 tokens