# Simulacro de Evacuación – FICCT (UAGRM)

Simulación en primera persona de un simulacro de evacuación por incendio en el edificio de la FICCT, hecha en **Unity 6 (6000.4.9f1)** con **URP**.

Un incendio empieza en los laboratorios del 4to piso. El jugador tiene que dar la alarma, ayudar a las personas heridas, revisar un aula y llegar al **patio (punto de encuentro)** mientras el fuego y el humo se propagan.

---

## Cómo ejecutarlo

- **Desde Unity:** abrir el proyecto, abrir la escena `Assets/Scenes/Escenario.unity` y pulsar **Play**.
- **Ejecutable:** abrir `EvacuacionesClase.exe` dentro de la carpeta del build. La carpeta completa tiene que estar junta (el `.exe` solo no funciona).

---

## Controles

| Tecla | Acción |
|---|---|
| **W A S D** | Moverse |
| **Mouse** | Mirar |
| **Shift izquierdo** (mantener) | Correr |
| **C** (mantener) | Agacharse (más lento, se respira menos humo) |
| **E** | Interactuar: ayudar a una persona herida, activar un pulsador, recoger un extintor, confirmar un aula vacía |
| **Clic izquierdo** (mantener) | Usar el extintor |
| **G** | Soltar el extintor |
| **Esc** | Menú de pausa (Continuar / Reiniciar / Salir) |
| **R** | Reiniciar (en la pantalla de resultados) |

---

## Desarrollo del simulacro

1. **0 – 30 s:** actividad normal. Las personas caminan entre aulas y pasillos, y algunas cambian de piso.
2. **30 s – empieza el fuego** en los laboratorios del 4to piso:
   - Se corta la energía: se apagan las luces normales y se encienden las de emergencia.
   - Una persona del 4to piso sale corriendo y gritando **“¡Fuego!”**.
   - El fuego crece y se propaga a las aulas vecinas cada 20 s.
3. **Alarma:** cuando el jugador ve el fuego o escucha el grito, puede activar un **pulsador**. Si nadie lo hace, la alarma suena sola 45 s después del inicio del fuego, y la misión del pulsador falla.
4. **Evacuación:** con la alarma, todas las personas evacúan hacia el patio por distintas rutas. Tres de ellas se caen heridas en el camino.
5. **Ruta bloqueada:** cuando el fuego baja al 3er piso, las gradas entre el 3er y el 4to piso se llenan de fuego y humo denso. Las personas recalculan su ruta hacia la escalera de emergencia.
6. **Final:** el simulacro termina cuando el jugador llega al patio con la alarma sonando, o si muere. Aparece la pantalla de resultados.

---

## Misiones

Se ven en todo momento en el panel de la esquina superior derecha.

| Misión | Cómo se cumple | Cuándo falla |
|---|---|---|
| **Salvar a las personas heridas** | Encontrar a las 3 personas que se caen al evacuar, presionar **E** para que te sigan y llevarlas al patio | Si el simulacro termina sin las 3 a salvo |
| **Activar la alarma con el pulsador** | Después de ver el fuego o escuchar el grito, presionar **E** en un pulsador (hay uno por piso, junto a la puerta de emergencia) | Si la alarma suena sola |
| **Revisar que quede vacía el Aula Izq 2 del Piso 3** | Después de la alarma, entrar al aula y confirmar con **E** cuando no quede nadie adentro | Si el simulacro termina sin revisarla |

**Resultado:** el simulacro es un **éxito** si el jugador sobrevive, llega al patio al menos el 80 % de las personas y se salva al menos 1 persona herida. Si no, es un **fracaso**, y la pantalla de resultados explica el motivo.

---

## Dónde está implementado cada requerimiento

Los scripts de emergencia están en `Assets/Scripts/Emergencia/`. Los objetos indicados están en la escena `Escenario`.

### 1. Ambiente de la FICCT

| Requerimiento | Implementación |
|---|---|
| Edificio de al menos 4 pisos | `Edificio` → `Piso_0` a `Piso_4` (5 pisos) |
| Varias aulas | `Piso_N/AulasIzq` y `Piso_N/AulasDer` (8 aulas por piso) |
| Un laboratorio | Las aulas del `Piso_4` |
| Una escalera | Gradas interiores (`Piso_N/Gradas`) y escalera de emergencia exterior (`Edificio/SalidaEmergencia`) |
| Patio como punto de encuentro | `Edificio/Exterior/Patio`, con el objeto `PuntoDeEncuentro` y su letrero |
| Al menos dos salidas, una de emergencia | Salida principal por las gradas y el extremo sur abierto. Salida de emergencia por la escalera exterior norte, con puertas en cada piso |
| Colisiones coherentes y no salir del escenario | Colliders de paredes, pisos y escaleras. `LimiteEscenario.cs` en el `Jugador` |

### 2. Personas en movimiento

| Requerimiento | Implementación |
|---|---|
| Al menos 20 personas con NavMesh en distintas aulas y pisos | 25 instancias del prefab `Persona` dentro de `Personas` (5 por piso), con `NavMeshAgent`. El NavMesh es el `NavMeshSurface` de `Edificio` |
| Actividad propia antes de la alarma | `PersonaEvacuando.cs` → `Rutina()`: van de aulas al pasillo usando los puntos de `PuntosDeNavegacion`, y a veces cambian de piso |
| Al sonar la alarma evacúan al punto de encuentro | `GestorEmergencia.cs` (evento `EmergenciaIniciada`) → `PersonaEvacuando.Evacuar()` |
| Variar la velocidad | `PersonaEvacuando.cs`: `rangoVelocidadRutina` y `rangoVelocidadEvacuacion` (cada persona sortea la suya) |
| Variar la ruta | `PersonaEvacuando.cs`: enum `Ruta` (Más corta, Emergencia, Principal) y `BuscarEscalera()` |
| Al menos una persona desorientada que el jugador guía | `PersonaEvacuando.cs` → `Desorientada()`. Marcadas: `Persona_P1_09` y `Persona_P3_18` |

### 3. Misiones extra

| Requerimiento | Implementación |
|---|---|
| Al menos 3 personas heridas; con **E** te siguen hasta la salida | `PersonaEvacuando.cs` (`seCaeAlEvacuar`, `Caerse()`, `Interactuar()`). Personas: `Persona_Herida_1_Piso1`, `_2_Piso2`, `_3_Piso4` |
| Interacción con la tecla E | `InteraccionJugador.cs` (en el `Jugador`) e interfaz `IInteractuable.cs` |
| Misión: activar el pulsador de alarma | `Pulsador.cs` (en el prefab `Marcador_Alarma`, uno por piso en `Emergencia`) y `GestorEmergencia.cs` (`SonarAlarma`, misión `IMision`) |
| Misión: revisar que un aula quede vacía | `RevisarAula.cs` en `Emergencia/RevisarAula_Piso3_AulaIzq2` |
| Lista de misiones | Interfaz `IMision.cs`. Panel en pantalla: `PanelMisiones.cs` |
| Pantalla de resultados: tiempo, personas salvadas, misiones, éxito o fracaso | `GestorResultados.cs` (cálculo) y `PantallaResultados.cs` (pantalla) |
| Reiniciar desde ahí | `PantallaResultados.cs`: botón **Reiniciar** y tecla **R** (también **Salir**) |

### 4. Nuevas implementaciones

| Requerimiento | Implementación |
|---|---|
| **4.1** Recoger el extintor | `Extintor.cs` (prefab `Extintor`, uno en la pared de cada piso, en `Emergencia`) |
| **4.1** Usarlo con raycast y partículas | `Extintor.cs` → `FuegoApuntado()` (cono de 15° + `Physics.Raycast` de línea de visión) y `CrearChorro()` (`ParticleSystem`) |
| **4.1** Fuegos pequeños se apagan, grandes no | `Fuego.cs` → `grande`, `fuerza`, `RecibirExtintor()` |
| **4.2** El fuego crece y aparece en zonas nuevas (corrutinas) | `Fuego.cs` → corrutina `Crecer()`. `PropagacionFuego.cs` → corrutina `Propagar()` (en `Emergencia/PuntosFuego`) |
| **4.2** Más daño de pie que agachado en el humo | `ControladorPrimeraPersona.cs` (agacharse con **C**), `Fuego.HumoAlcanza()` y `SaludJugador.cs` → `DanoHumo()` / `RespirarHumo()` |
| **4.3** Ruta bloqueada por fuego o humo denso | `RutaBloqueada.cs` en `Emergencia/RutaBloqueada_GradasPiso3` |
| **4.3** Las personas recalculan con NavMeshObstacle con carve | `RutaBloqueada.Bloquear()` → `NavMeshObstacle` con `carving = true` |
| **4.4** Señales de salida con material de Shader Graph según el estado | Shader Graph `Assets/Materiales/SG_SenalSalida.shadergraph`, material `Mat_SenalSalida` y `SenalSalida.cs` (en el prefab `Marcador_Salida` y en `Emergencia/SenalesGradas`) |
| **4.4** Se cortan las luces normales y quedan las de emergencia | `IluminacionEmergencia.cs` en el objeto `Iluminacion` (`LucesNormales` / `LucesEmergencia`). Balizas rojas: `LucesAlarma.cs` |

---

## Otros detalles

- **Aviso de fuego:** `PersonaEvacuando.cs` (`avisaFuego`, en `Persona_P4_24`) con el audio `GritoFuego.mp3`.
- **Carteles de piso** en las gradas: `RotulosPiso` (“PISO 1” a “PISO 4”).
- **Menú de pausa:** `MenuPausa.cs`.
- **Extintor sin atravesar paredes:** cámara superpuesta de URP (capa `Mano`) en `Extintor.cs`.
