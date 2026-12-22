# Plánovač leteckých tras a simulátor (AircraftSimulator)

Desktopová aplikace v **C# / WPF (.NET)** pro plánování a simulaci leteckých tras s ohledem na výškový profil terénu, technické limity jednotlivých tříd letadel a dostupnost letišť pro doplnění paliva.

## Hlavní funkce

* **Dvouúrovňové plánování tras:**
  * **Algoritmus A\*** (`GridPathfinder`) prohledává výškovou mřížku terénu a automaticky navrhuje bezpečný oblet horských masivů.
  * **Dijkstrův algoritmus** (`RoutePlanner`) vyhledává optimální posloupnost mezipřistání na letištích s možností dotankování, pokud dolet letadla nestačí na přímý let.
* **4 třídy letadel:** Regionální turbovrtulové, Střednětraťové dopravní, Dálkové velkokapacitní a Vysokohorské nákladní — každá třída má vlastní dostup, dolet, cestovní rychlost a minimální délku vzletové a přistávací dráhy (VPD).
* **Předpřipravené regionální scénáře:** *Německo*, *Himálaj* a *USA* s vektorovými geografickými obrysy a výškovou mapou.
* **Interaktivní mapa a animace:** Plynulá animace pohybu letadel podél vypočítaných tras (pauza, rychlost `1×` / `2×` / `4×`), sbalitelné ovládací panely a bezpečný režim přidávání nových letišť kliknutím do mapy.
* **Ukládání a načítání scénářů:** Export a import upravených map, letišť a naplánovaných letů ve formátu **JSON**.

## Architektura řešení

Projekt je rozdělen do tří samostatných vrstev:

```text
AircraftSimulator/
├── AircraftSimulator.Domain/       # Čistá doménová logika bez závislosti na UI
│   ├── Models/                     # Aircraft (+ 4 podtřídy), Airport, TerrainMap, SimulationScenario
│   ├── Services/                   # RoutePlanner, GridPathfinder, ScenarioTemplateFactory, ScenarioJsonStorage
│   └── Exceptions/                 # Vlastní výjimky pro validaci a práci se soubory
├── AirCraftSimulator/              # Grafické rozhraní WPF
│   ├── Rendering/                  # MapCanvasRenderer, GeographicOverlayProvider, FlightAnimationController
│   └── MainWindow.xaml(.cs)        # Propojení UI s doménovou vrstvou
└── AircraftSimulator.Tests/        # Jednotkové testy (xUnit) pokrývající modely, algoritmy i JSON serializaci
