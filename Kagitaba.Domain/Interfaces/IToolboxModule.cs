namespace Kagitaba.Domain.Interfaces;

// Plugin-Schnittstelle für erweiterbare Security-Mini-Tools im Dashboard (Open-Closed-Prinzip).
// Neue Werkzeuge (z. B. 2FA-Generator, Entropie-Checker) müssen nur dieses Interface implementieren.
public interface IToolboxModule
{
    // Eindeutige technische Kennung des Moduls.
    string Id { get; }

    // Anzeigename im Dashboard.
    string Name { get; }

    // Kurze Beschreibung, was das Tool macht.
    string Description { get; }

    //MudBlazor-Icon-String für die Darstellung in der UI.
    string Icon { get; }

    //Verweis auf die Blazor-Komponente (z. B. typeof(EntropyCheckerWidget)), die gerendert wird.
    Type ComponentType { get; }
}