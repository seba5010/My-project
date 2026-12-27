using System;

namespace VillaDelChef.Network.Modes
{
    public enum LeccionEscuela
    {
        Moverse = 0,
        Saltar = 1,
        Puno = 2,
        Patada = 3,
        ComboPunos = 4,
        Remate = 5,
        Gancho = 6,
        Barrida = 7,
        ComboAereo = 8,
        Defensa = 9
    }

    public enum ErrorComboEscuela
    {
        Ninguno = 0,
        MuyRapido = 1,
        MuyLento = 2,
        Lejos = 3
    }

    public enum ModoEntradaEscuela
    {
        Teclado = 0,
        Mando = 1,
        Pantalla = 2
    }

    /// <summary>Foto del Peleador en un paso de simulación para detectar avances sin acoplarse a la UI.</summary>
    public struct InstantaneaPeleador
    {
        public float X;
        public float Y;
        public float Tiempo;
        public EstadoPelea Estado;
        public int Cadena;
        public bool YaPego;
        public bool EnElAire;

        public static InstantaneaPeleador Tomar(Peleador p) => new InstantaneaPeleador
        {
            X = p.X,
            Y = p.Y,
            Tiempo = p.Tiempo,
            Estado = p.Estado,
            Cadena = p.Cadena,
            YaPego = p.YaPego,
            EnElAire = p.EnElAire
        };
    }

    /// <summary>
    /// Reglas puras de la Escuela de Pelea (10 lecciones): avance, combos, errores y secuencias de botones.
    /// Sin dependencias de Unity para poder probarse a 60 pasos por segundo.
    /// </summary>
    public sealed class EscuelaPeleaLogica
    {
        public const int TotalLecciones = 10;
        public const float XMarcaIzquierda = -2.4f;
        public const float XMarcaDerecha = 2.4f;
        private const float RadioMarca = 0.65f;

        private bool _apretoMuyRapido;

        public int Indice { get; private set; }
        public LeccionEscuela LeccionActual => (LeccionEscuela)Math.Min(Indice, TotalLecciones - 1);
        public bool Completada => Indice >= TotalLecciones;
        public int Progreso { get; private set; }
        public int Meta { get; private set; }
        public bool MarcaIzquierda { get; private set; }
        public bool MarcaDerecha { get; private set; }
        public int PasoCombo { get; private set; }
        public ErrorComboEscuela UltimoError { get; private set; }
        public string ConsejoError { get; private set; } = "";
        public bool LeccionCumplida => !Completada && Progreso >= Meta;

        public static bool EsLeccionDeAtaque(LeccionEscuela l) =>
            l >= LeccionEscuela.Puno && l <= LeccionEscuela.ComboAereo;

        public static float DuracionDemo(LeccionEscuela l) =>
            l == LeccionEscuela.ComboPunos || l == LeccionEscuela.Remate || l == LeccionEscuela.ComboAereo
                ? 2.4f
                : 1.8f;

        /// <summary>
        /// Decide la siguiente pulsación de la demostración cuando no hay pausa de impacto.
        /// El botón se guarda en <paramref name="pendiente"/> hasta que Avanzar lo consuma.
        /// </summary>
        public static bool SiguientePasoDemo(
            LeccionEscuela leccion,
            float tDemo,
            Peleador yo,
            ref int paso,
            ref ControlPelea pendiente)
        {
            if (yo == null) return false;
            switch (leccion)
            {
                case LeccionEscuela.Puno:
                    if (paso == 0 && tDemo > 0.25f) { pendiente.Puno = true; paso = 1; return true; }
                    break;
                case LeccionEscuela.Patada:
                    if (paso == 0 && tDemo > 0.25f) { pendiente.Patada = true; paso = 1; return true; }
                    break;
                case LeccionEscuela.ComboPunos:
                    if (paso == 0 && tDemo > 0.2f) { pendiente.Puno = true; paso = 1; return true; }
                    if (paso == 1 && yo.Estado == EstadoPelea.Puno && yo.Cadena == 1 && yo.YaPego) { pendiente.Puno = true; paso = 2; return true; }
                    if (paso == 2 && yo.Estado == EstadoPelea.Puno && yo.Cadena == 2 && yo.YaPego) { pendiente.Puno = true; paso = 3; return true; }
                    break;
                case LeccionEscuela.Remate:
                    if (paso == 0 && tDemo > 0.2f) { pendiente.Puno = true; paso = 1; return true; }
                    if (paso == 1 && yo.Estado == EstadoPelea.Puno && yo.Cadena == 1 && yo.YaPego) { pendiente.Puno = true; paso = 2; return true; }
                    if (paso == 2 && yo.Estado == EstadoPelea.Puno && yo.Cadena == 2 && yo.YaPego) { pendiente.Patada = true; paso = 3; return true; }
                    break;
                case LeccionEscuela.Gancho:
                    if (paso == 0 && tDemo > 0.25f) { pendiente.Abajo = true; pendiente.Puno = true; paso = 1; return true; }
                    break;
                case LeccionEscuela.Barrida:
                    if (paso == 0 && tDemo > 0.25f) { pendiente.Abajo = true; pendiente.Patada = true; paso = 1; return true; }
                    break;
                case LeccionEscuela.ComboAereo:
                    if (paso >= 1 && (yo.Estado == EstadoPelea.Gancho || yo.Estado == EstadoPelea.Salto || yo.Estado == EstadoPelea.PatadaAerea))
                        pendiente.Mover = yo.Mira;
                    if (paso == 0 && tDemo > 0.2f) { pendiente.Abajo = true; pendiente.Puno = true; paso = 1; return true; }
                    if (paso == 1 && yo.Estado == EstadoPelea.Gancho && yo.YaPego) { pendiente.Saltar = true; pendiente.Mover = yo.Mira; paso = 2; return true; }
                    if (paso == 2 && yo.Estado == EstadoPelea.Salto && yo.Tiempo > 0.14f) { pendiente.Patada = true; pendiente.Mover = yo.Mira; paso = 3; return true; }
                    break;
            }
            return false;
        }

        public EscuelaPeleaLogica()
        {
            Reiniciar();
        }

        public void Reiniciar()
        {
            Indice = 0;
            PrepararLeccion();
        }

        public void AvanzarLeccion()
        {
            if (Indice < TotalLecciones) Indice++;
            PrepararLeccion();
        }

        public void IrALeccion(int indice)
        {
            Indice = Math.Max(0, Math.Min(TotalLecciones, indice));
            PrepararLeccion();
        }

        private void PrepararLeccion()
        {
            Progreso = 0;
            MarcaIzquierda = false;
            MarcaDerecha = false;
            PasoCombo = 0;
            UltimoError = ErrorComboEscuela.Ninguno;
            ConsejoError = "";
            _apretoMuyRapido = false;
            Meta = MetaDe(LeccionActual);
        }

        private static int MetaDe(LeccionEscuela l)
        {
            switch (l)
            {
                case LeccionEscuela.Moverse:
                case LeccionEscuela.Saltar:
                case LeccionEscuela.Puno:
                case LeccionEscuela.Patada:
                    return 2;
                case LeccionEscuela.Defensa:
                    return 3;
                default:
                    return 1;
            }
        }

        /// <summary>
        /// Evalúa un paso de 60 Hz comparando el estado antes y después de avanzar.
        /// Devuelve true cuando la lección actual se acaba de cumplir en este paso.
        /// </summary>
        public bool Observar(
            InstantaneaPeleador antes,
            InstantaneaPeleador ahora,
            bool conectoMio,
            bool rivalEnElAire,
            ControlPelea control,
            float distanciaX,
            ResultadoGolpe resultadoMio = ResultadoGolpe.Nada)
        {
            if (Completada || LeccionCumplida) return false;

            switch (LeccionActual)
            {
                case LeccionEscuela.Moverse:
                    if (!MarcaIzquierda && Math.Abs(ahora.X - XMarcaIzquierda) <= RadioMarca)
                    {
                        MarcaIzquierda = true;
                        Progreso++;
                    }
                    if (!MarcaDerecha && Math.Abs(ahora.X - XMarcaDerecha) <= RadioMarca)
                    {
                        MarcaDerecha = true;
                        Progreso++;
                    }
                    break;

                case LeccionEscuela.Saltar:
                    if (antes.Estado != EstadoPelea.Salto && ahora.Estado == EstadoPelea.Salto)
                        Progreso++;
                    break;

                case LeccionEscuela.Puno:
                    if (conectoMio && ahora.Estado == EstadoPelea.Puno)
                        Progreso++;
                    break;

                case LeccionEscuela.Patada:
                    if (conectoMio && ahora.Estado == EstadoPelea.Patada)
                        Progreso++;
                    break;

                case LeccionEscuela.ComboPunos:
                    ObservarComboPunos(antes, ahora, conectoMio, control, distanciaX);
                    break;

                case LeccionEscuela.Remate:
                    ObservarRemate(antes, ahora, conectoMio, control, distanciaX);
                    break;

                case LeccionEscuela.Gancho:
                    if (conectoMio && ahora.Estado == EstadoPelea.Gancho)
                    {
                        PasoCombo = 1;
                        Progreso = 1;
                        LimpiarError();
                    }
                    break;

                case LeccionEscuela.Barrida:
                    if (conectoMio && ahora.Estado == EstadoPelea.Barrida)
                    {
                        PasoCombo = 1;
                        Progreso = 1;
                        LimpiarError();
                    }
                    break;

                case LeccionEscuela.ComboAereo:
                    ObservarComboAereo(antes, ahora, conectoMio, rivalEnElAire, control, distanciaX);
                    break;

                case LeccionEscuela.Defensa:
                    if (resultadoMio == ResultadoGolpe.Bloqueado)
                    {
                        Progreso++;
                        LimpiarError();
                    }
                    else if (resultadoMio == ResultadoGolpe.Golpe || resultadoMio == ResultadoGolpe.Derribo || resultadoMio == ResultadoGolpe.RompeGuardia)
                    {
                        ConsejoError = "Mantén apretada la defensa antes del golpe";
                    }
                    break;
            }

            return LeccionCumplida;
        }

        private void ObservarComboPunos(InstantaneaPeleador antes, InstantaneaPeleador ahora, bool conectoMio, ControlPelea control, float distanciaX)
        {
            if (antes.Estado == EstadoPelea.Puno && !antes.YaPego && control.Puno)
                _apretoMuyRapido = true;

            if (conectoMio && ahora.Estado == EstadoPelea.Puno)
            {
                _apretoMuyRapido = false;
                if (ahora.Cadena == 1)
                {
                    PasoCombo = 1;
                    LimpiarError();
                }
                else if (ahora.Cadena == 2 && PasoCombo >= 1)
                {
                    PasoCombo = 2;
                    LimpiarError();
                }
                else if (ahora.Cadena == 3 && PasoCombo >= 2)
                {
                    PasoCombo = 3;
                    Progreso = 1;
                    LimpiarError();
                }
                return;
            }

            bool corto = antes.Estado == EstadoPelea.Puno && ahora.Estado == EstadoPelea.Guardia;
            if (corto)
            {
                if (!antes.YaPego && distanciaX > 2.45f) RegistrarError(ErrorComboEscuela.Lejos);
                else if (_apretoMuyRapido) RegistrarError(ErrorComboEscuela.MuyRapido);
                else if (PasoCombo > 0) RegistrarError(ErrorComboEscuela.MuyLento);
                PasoCombo = 0;
                _apretoMuyRapido = false;
            }
        }

        private void ObservarRemate(InstantaneaPeleador antes, InstantaneaPeleador ahora, bool conectoMio, ControlPelea control, float distanciaX)
        {
            if (antes.Estado == EstadoPelea.Puno && !antes.YaPego && (control.Puno || control.Patada))
                _apretoMuyRapido = true;

            if (conectoMio)
            {
                _apretoMuyRapido = false;
                if (ahora.Estado == EstadoPelea.Puno && ahora.Cadena == 1)
                {
                    PasoCombo = 1;
                    LimpiarError();
                }
                else if (ahora.Estado == EstadoPelea.Puno && ahora.Cadena == 2 && PasoCombo >= 1)
                {
                    PasoCombo = 2;
                    LimpiarError();
                }
                else if (ahora.Estado == EstadoPelea.Remate && PasoCombo >= 2)
                {
                    PasoCombo = 3;
                    Progreso = 1;
                    LimpiarError();
                }
                else if (ahora.Estado == EstadoPelea.Patada)
                {
                    // Pateó después de volver a Guardia: muy lento para encadenar el remate.
                    PasoCombo = 0;
                    RegistrarError(ErrorComboEscuela.MuyLento);
                }
                return;
            }

            bool corto = (antes.Estado == EstadoPelea.Puno || antes.Estado == EstadoPelea.Remate) && ahora.Estado == EstadoPelea.Guardia;
            if (corto)
            {
                if (!antes.YaPego && distanciaX > 2.6f) RegistrarError(ErrorComboEscuela.Lejos);
                else if (_apretoMuyRapido) RegistrarError(ErrorComboEscuela.MuyRapido);
                else if (PasoCombo > 0) RegistrarError(ErrorComboEscuela.MuyLento);
                PasoCombo = 0;
                _apretoMuyRapido = false;
            }
        }

        private void ObservarComboAereo(InstantaneaPeleador antes, InstantaneaPeleador ahora, bool conectoMio, bool rivalEnElAire, ControlPelea control, float distanciaX)
        {
            if (antes.Estado == EstadoPelea.Gancho && !antes.YaPego && control.Saltar)
                _apretoMuyRapido = true;

            if (conectoMio && ahora.Estado == EstadoPelea.Gancho)
            {
                PasoCombo = 1;
                _apretoMuyRapido = false;
                LimpiarError();
                return;
            }

            if (PasoCombo == 1 && antes.Estado == EstadoPelea.Gancho && ahora.Estado == EstadoPelea.Salto)
            {
                PasoCombo = 2;
                _apretoMuyRapido = false;
                LimpiarError();
                return;
            }

            if (PasoCombo >= 2 && conectoMio && ahora.Estado == EstadoPelea.PatadaAerea && rivalEnElAire)
            {
                PasoCombo = 3;
                Progreso = 1;
                LimpiarError();
                return;
            }

            bool cayoSinCumplir = PasoCombo > 0 && !ahora.EnElAire && ahora.Estado == EstadoPelea.Guardia
                && (antes.Estado == EstadoPelea.Gancho || antes.Estado == EstadoPelea.Salto || antes.Estado == EstadoPelea.PatadaAerea);
            if (cayoSinCumplir)
            {
                if (distanciaX > 2.5f) RegistrarError(ErrorComboEscuela.Lejos);
                else if (_apretoMuyRapido) RegistrarError(ErrorComboEscuela.MuyRapido);
                else RegistrarError(ErrorComboEscuela.MuyLento);
                PasoCombo = 0;
                _apretoMuyRapido = false;
            }
        }

        private void RegistrarError(ErrorComboEscuela error)
        {
            UltimoError = error;
            switch (error)
            {
                case ErrorComboEscuela.MuyRapido:
                    ConsejoError = "Muy rápido: aprieta cuando el golpe toque";
                    break;
                case ErrorComboEscuela.MuyLento:
                    ConsejoError = "Muy lento: aprieta apenas toque";
                    break;
                case ErrorComboEscuela.Lejos:
                    ConsejoError = "Estás lejos: acércate";
                    break;
                default:
                    ConsejoError = "";
                    break;
            }
        }

        private void LimpiarError()
        {
            UltimoError = ErrorComboEscuela.Ninguno;
            ConsejoError = "";
        }

        public static string Titulo(LeccionEscuela l)
        {
            switch (l)
            {
                case LeccionEscuela.Moverse: return "MOVERSE";
                case LeccionEscuela.Saltar: return "SALTAR";
                case LeccionEscuela.Puno: return "PUÑO";
                case LeccionEscuela.Patada: return "PATADA";
                case LeccionEscuela.ComboPunos: return "COMBO DE PUÑOS";
                case LeccionEscuela.Remate: return "REMATE";
                case LeccionEscuela.Gancho: return "GANCHO";
                case LeccionEscuela.Barrida: return "BARRIDA";
                case LeccionEscuela.ComboAereo: return "COMBO AÉREO";
                case LeccionEscuela.Defensa: return "DEFENSA";
                default: return "";
            }
        }

        public static string Instruccion(LeccionEscuela l)
        {
            switch (l)
            {
                case LeccionEscuela.Moverse: return "Camina hasta tocar las dos marcas luminosas del piso.";
                case LeccionEscuela.Saltar: return "Salta 2 veces para esquivar o atacar desde arriba.";
                case LeccionEscuela.Puno: return "Acércate al rival y conecta 2 puños.";
                case LeccionEscuela.Patada: return "La patada llega más lejos.";
                case LeccionEscuela.ComboPunos: return "Conecta puño, puño y puño seguidos.";
                case LeccionEscuela.Remate: return "Encadena puño, puño y patada para rematar.";
                case LeccionEscuela.Gancho: return "El gancho levanta al rival.";
                case LeccionEscuela.Barrida: return "La barrida lo bota al piso.";
                case LeccionEscuela.ComboAereo: return "Conecta gancho, salta y pega patada en el aire.";
                case LeccionEscuela.Defensa: return "Bloquea 3 golpes seguidos manteniendo la defensa.";
                default: return "";
            }
        }

        /// <summary>Secuencia de botones/iconos para cada lección según el tipo de entrada.</summary>
        public static string[] SecuenciaBotones(LeccionEscuela l, ModoEntradaEscuela modo)
        {
            switch (modo)
            {
                case ModoEntradaEscuela.Teclado:
                    switch (l)
                    {
                        case LeccionEscuela.Moverse: return new[] { "A", "D" };
                        case LeccionEscuela.Saltar: return new[] { "W" };
                        case LeccionEscuela.Puno: return new[] { "J" };
                        case LeccionEscuela.Patada: return new[] { "K" };
                        case LeccionEscuela.ComboPunos: return new[] { "J", "J", "J" };
                        case LeccionEscuela.Remate: return new[] { "J", "J", "K" };
                        case LeccionEscuela.Gancho: return new[] { "S + J" };
                        case LeccionEscuela.Barrida: return new[] { "S + K" };
                        case LeccionEscuela.ComboAereo: return new[] { "S + J", "W", "K" };
                        case LeccionEscuela.Defensa: return new[] { "L" };
                    }
                    break;

                case ModoEntradaEscuela.Mando:
                    switch (l)
                    {
                        case LeccionEscuela.Moverse: return new[] { "IZQ", "DER" };
                        case LeccionEscuela.Saltar: return new[] { "A" };
                        case LeccionEscuela.Puno: return new[] { "X" };
                        case LeccionEscuela.Patada: return new[] { "B" };
                        case LeccionEscuela.ComboPunos: return new[] { "X", "X", "X" };
                        case LeccionEscuela.Remate: return new[] { "X", "X", "B" };
                        case LeccionEscuela.Gancho: return new[] { "ABAJO + X" };
                        case LeccionEscuela.Barrida: return new[] { "ABAJO + B" };
                        case LeccionEscuela.ComboAereo: return new[] { "ABAJO + X", "A", "B" };
                        case LeccionEscuela.Defensa: return new[] { "RB" };
                    }
                    break;

                case ModoEntradaEscuela.Pantalla:
                    switch (l)
                    {
                        case LeccionEscuela.Moverse: return new[] { "flecha_izq", "flecha_der" };
                        case LeccionEscuela.Saltar: return new[] { "boton_salto" };
                        case LeccionEscuela.Puno: return new[] { "boton_puno" };
                        case LeccionEscuela.Patada: return new[] { "boton_patada" };
                        case LeccionEscuela.ComboPunos: return new[] { "boton_puno", "boton_puno", "boton_puno" };
                        case LeccionEscuela.Remate: return new[] { "boton_puno", "boton_puno", "boton_patada" };
                        case LeccionEscuela.Gancho: return new[] { "flecha_abajo+boton_puno" };
                        case LeccionEscuela.Barrida: return new[] { "flecha_abajo+boton_patada" };
                        case LeccionEscuela.ComboAereo: return new[] { "flecha_abajo+boton_puno", "boton_salto", "boton_patada" };
                        case LeccionEscuela.Defensa: return new[] { "boton_defensa" };
                    }
                    break;
            }
            return Array.Empty<string>();
        }
    }
}
