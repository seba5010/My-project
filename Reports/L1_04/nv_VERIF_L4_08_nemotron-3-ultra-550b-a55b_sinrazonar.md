| caso | saldo tras cobro | saldo final | progreso | reembolso como ingreso |
|------|------------------|-------------|----------|------------------------|
| 1. Compra normal (3×40=120), guardado OK | 880 | 880 | sí | no |
| 2. Compra normal, guardado FALLA | 880 | 1000 | no | no |
| 3. Envío exprés (120×1.25=150), guardado OK | 850 | 850 | no | no |
| 4. Envío exprés, guardado FALLA | 850 | 1000 | no | no |
| 5. Reentrada (doble clic) | 1000 | 1000 | no | no |

VEREDICTO OK

---
nvidia/nemotron-3-ultra-550b-a55b · 7 s · uso {'prompt_tokens': 4880, 'completion_tokens': 207, 'total_tokens': 5087, 'prompt_tokens_details': {'cached_tokens': 0}, 'completion_tokens_details': {'reasoning_tokens': 0}}