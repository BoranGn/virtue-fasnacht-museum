using Godot;

namespace BCSVRMuseum;

/// <summary>Switch controller hints and exhibition buttons between German and English.</summary>
public partial class MuseumLanguage : Node
{
	public XRController3D Controller { get; set; }

	private readonly Translation _de = new() { Locale = "de" };
	private bool _german = true;
	private bool _wasPressed;
	private string _previousLocale;



	public override void _Ready()
	{

		_previousLocale = TranslationServer.GetLocale();
		_de.AddMessage("Hold: Exhibition menu", "Halten: Ausstellungsmenü");
		_de.AddMessage("Tilt: Walk", "Neigen: Gehen");
		_de.AddMessage("Hold: Search", "Halten: Suche");
		_de.AddMessage("Press: Select", "Drücken: Auswählen");
		_de.AddMessage("Hold: Grab objects", "Halten: Greifen");
		_de.AddMessage("Tilt: Turn", "Neigen: Drehen");
		_de.AddMessage("Use as pointer", "Als Zeiger verwenden");
		_de.AddMessage("Choose an exhibition", "Ausstellung auswählen");
		_de.AddMessage("Many Masks, Many Stories", "Vieli Larve, Vieli Gschicht");
		_de.AddMessage("The Sounds of Fasnacht", "D'Kläng vo de Fasnacht");
		_de.AddMessage("Explore Fasnacht", "Entdecke Fasnacht");
		_de.AddMessage("Choose next Action:", "Aktion auswählen");
		_de.AddMessage("Original Size\n", "Originalgrösse\n");
		_de.AddMessage("Similarity Search", "Ähnlichkeitssuche");
		_de.AddMessage("Click this screen,\n then type on the keyboard.", "Klicken Sie auf dieses Feld und geben Sie einen Suchbegriff ein.");
		_de.AddMessage("Back to:", "Zum");
		_de.AddMessage("Deutsch", "English");
		_de.AddMessage("Toggle hints", "Hinweise ein/aus");
		TranslationServer.AddTranslation(_de);
		TranslationServer.SetLocale(_german ? "de" : "en");
		_wasPressed = Controller.IsButtonPressed("ax_button");
	}

	public override void _Process(double delta)
	{
		bool pressed = Controller.IsButtonPressed("ax_button");
		if (pressed && !_wasPressed)
		{
			_german = !_german;
			TranslationServer.SetLocale(_german ? "de" : "en");
		}
		_wasPressed = pressed;
	}

	public override void _ExitTree()
	{
		TranslationServer.RemoveTranslation(_de);
		TranslationServer.SetLocale(_previousLocale);
	}
}

