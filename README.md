# 3D Autonomous Drone Simulator & Adversarial AI Testing

A realistic 3D autonomous drone simulation developed in **Unity (C#)**, combining physics-based flight dynamics, PID stabilization, 3D A* pathfinding, real-time weather integration, and reinforcement learning / adversarial testing using **Unity ML-Agents**.

## Key Features & Technical Systems
* **Physics-Based Flight Dynamics & PID Control:** Custom quadcopter physics simulation with PID controllers for altitude hold, pitch/roll stabilization, and responsive waypoint tracking.
* **Autonomous Navigation & Pick-and-Place:** 3D grid/graph **A\* pathfinding** enabling autonomous obstacle avoidance and object transport missions between real-world mapped coordinates.
* **Dynamic Weather System & API Integration:** Real-time weather state synchronization via external weather API (wind vectors, turbulence, visibility, and environmental effects impacting flight stability).
* **Cybersecurity & Adversarial AI (ML-Agents):** Simulation of sensor degradation, GPS spoofing/jamming scenarios, and adversarial interference evaluated with **Unity ML-Agents** reinforcement learning policies.
* **Telemetry & Flight Logging:** Real-time flight telemetry recording with **KML export** support for visualizing 3D flight paths in external GIS tools (e.g., Google Earth).

## Tech Stack
* **Engine:** Unity (URP / 3D Physics)
* **Language:** C#
* **AI & Navigation:** Unity ML-Agents, Custom 3D A* Pathfinding, PID Controllers
* **APIs & Data Formats:** REST Weather API (JSON), KML Telemetry Export
* **Version Control:** Git / SmartGit

## Setup & Configuration
1. Clone the repository and open the project in **Unity Hub**.
2. To enable live weather fetching, insert your own API key in the weather manager inspector / local configuration file (do not commit personal API keys).
3. Open the main simulation scene under `Assets/Scenes/` and press **Play**.

## Controls
* `WASD / Arrow Keys` – Manual Pitch & Roll override
* `Space / Left Shift` – Throttle Up / Down
* `Tab` – Switch between Manual, Autonomous A* Waypoint, and ML-Agents modes
* `C` – Toggle Camera Views (Follow / FPV / Free Cam)
