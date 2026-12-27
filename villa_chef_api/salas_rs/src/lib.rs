//! Módulo de Python: expone las salas a Django (`import salas_rs`).
pub mod salas;

use std::sync::{Mutex, PoisonError};

use pyo3::prelude::*;

/// Gestor de salas compartido por todas las conexiones del proceso.
#[pyclass(frozen)]
struct Gestor(Mutex<salas::Salas>);

#[pymethods]
impl Gestor {
    #[new]
    fn new() -> Self {
        Gestor(Mutex::new(salas::Salas::default()))
    }

    /// Procesa un mensaje. Devuelve `[(jugador, json), ...]` con lo que hay que enviar.
    fn recibir(&self, jugador: &str, texto: &str, ahora: f64) -> Vec<(String, String)> {
        self.abrir().recibir(jugador, texto, ahora)
    }

    /// El jugador se desconectó.
    fn salir(&self, jugador: &str) -> Vec<(String, String)> {
        self.abrir().salir(jugador)
    }

    /// Cierra salas vencidas por inactividad.
    fn limpiar(&self, ahora: f64) -> Vec<(String, String)> {
        self.abrir().limpiar(ahora)
    }

    /// Partidas terminadas por guardar: `(ganador, perdedor, ventas_ganador, ventas_perdedor, pelea, modo, empate)`.
    fn resultados(&self) -> Vec<(String, String, i64, i64, bool, String, bool)> {
        self.abrir()
            .sacar_resultados()
            .into_iter()
            .map(|r| (r.ganador, r.perdedor, r.ventas_ganador, r.ventas_perdedor, r.pelea, r.modo, r.empate))
            .collect()
    }

    /// Salas abiertas en este momento.
    fn total(&self) -> usize {
        self.abrir().total()
    }
}

impl Gestor {
    fn abrir(&self) -> std::sync::MutexGuard<'_, salas::Salas> {
        self.0.lock().unwrap_or_else(PoisonError::into_inner)
    }
}

#[pymodule]
fn salas_rs(m: &Bound<'_, PyModule>) -> PyResult<()> {
    m.add_class::<Gestor>()
}
