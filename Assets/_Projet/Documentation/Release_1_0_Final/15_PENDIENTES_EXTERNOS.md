# 15 — Registro de Exclusiones y Pendientes Externos
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  

---

## 1. Exclusión Obligatoria 1: Personajes y Spritesheets (`EXCLUIDO_PERSONAJES_PENDIENTE_USUARIO`)

De acuerdo con las instrucciones taxativas del propietario del proyecto, el trabajo visual, anatómico y de animación de personajes se encuentra reservado exclusivamente para la intervención manual del usuario.

### Elementos Protegidos e Intactos
- **Spritesheets y Atlas**: Ningún spritesheet de personaje ha sido modificado, regenerado, sobrescrito ni reasignado.
- **Animator Controllers y Perfiles**: Los controladores de animación y ScriptableObjects de personajes (`CharacterSO`) se mantuvieron 100% inalterados.
- **Defectos Catalogados para Revisión del Usuario**:
  - `AmbientCharacterSystemEditModeTests.VDC_QA_AMBIENT_001_FullSuite`: Notificación de discrepancia geométrica en Frame 0 de Amaro (132×152 vs canvas de 210×136).
  - Casos históricos de QA 5.2 y 5.3 (pivotes y recomposición de medio cuerpo del chef).
- **Criterio de Certificación**: Estos aspectos quedan catalogados formalmente como `EXCLUIDO_PERSONAJES_PENDIENTE_USUARIO`. Su aprobación se producirá en la revisión manual que el usuario realice de sus propios assets gráficos.

---

## 2. Exclusión Obligatoria 2: Plataforma Android (`EXCLUIDO_ANDROID`)

- La adaptación final a Android (generación de bundles APK/AAB, integración de Google Play Services, pruebas físicas en hardware táctil y configuración de permisos de almacenamiento/audio móvil) ha sido formalmente pospuesta para la siguiente fase.
- La arquitectura C# preserva la compatibilidad modular móvil (Safe Area, controladores híbridos Touch/Mouse), garantizando una transición inmediata una vez concluida y certificada la versión de Windows PC.

---

## 3. Política de Control de Versiones (Git & Push)
- En cumplimiento estricto de las reglas del proyecto, **NO se ha realizado ningún git commit ni git push**.
- Todo el trabajo queda reflejado en el espacio de trabajo local, compilado en la carpeta de Release `Builds/Windows/VillaDelChef_Release/` y documentado en `Assets/_Projet/Documentation/Release_1_0_Final/` a la espera de la autorización final del usuario.
