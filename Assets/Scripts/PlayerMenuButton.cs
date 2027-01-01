using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlayerMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    private static readonly string[] MaleNames =
    {
        "Aldren", "Brennar", "Corvin", "Darian", "Eldric", "Fenric", "Garran", "Halven",
        "Ivar", "Joren", "Kael", "Lucan", "Marek", "Noren", "Orin", "Perrin",
        "Rovan", "Stellan", "Toren", "Ulric", "Valen", "Wystan", "Yorik", "Zarek",
        "Adric", "Alaric", "Arven", "Ardal", "Ansel", "Athel", "Auron", "Armin",
        "Balin", "Barend", "Bastian", "Beric", "Bors", "Brann", "Brevin", "Brynjar",
        "Cadric", "Caelan", "Carver", "Cassian", "Cedric", "Cormac", "Crispin", "Cyrus",
        "Dain", "Davren", "Degen", "Dermot", "Doran", "Draven", "Duncan", "Durin",
        "Eamon", "Edric", "Einar", "Elian", "Emeric", "Endric", "Erland", "Evander",
        "Fabian", "Falk", "Faron", "Felix", "Feran", "Finnian", "Florian", "Freyr",
        "Gael", "Galen", "Gareth", "Gavin", "Gideon", "Godric", "Gorin", "Gregor",
        "Hakon", "Hamlin", "Harald", "Hector", "Henrik", "Hewin", "Hroth", "Hugo",
        "Idris", "Ignar", "Ilan", "Ingar", "Iren", "Irvin", "Iskell", "Iven",
        "Jarek", "Jasper", "Jeran", "Jorin", "Jory", "Julian", "Jurgen", "Justan",
        "Kalen", "Kaspar", "Kellan", "Kenric", "Kieran", "Kjell", "Korin", "Kyren",
        "Lars", "Leander", "Leon", "Leoric", "Lindon", "Lorcan", "Lothar", "Lysander",
        "Magnus", "Malric", "Marlon", "Mathis", "Merrick", "Milo", "Mordren", "Morten",
        "Nadir", "Narek", "Nathan", "Niall", "Nikol", "Nils", "Nolan", "Norric",
        "Oberon", "Odran", "Oisin", "Olav", "Oren", "Osric", "Otmar", "Owen",
        "Pascal", "Pavel", "Percival", "Phelan", "Pierce", "Quillan", "Quinlan", "Quirin",
        "Ragnar", "Rasmus", "Redric", "Reiner", "Rhys", "Roland", "Ronan", "Rurik",
        "Sander", "Sevran", "Silas", "Sigurd", "Soren", "Stefan", "Sven", "Sylvan",
        "Taran", "Tavian", "Theron", "Tomas", "Tristan", "Trond", "Tyren", "Tycho",
        "Ulf", "Ulvar", "Urban", "Varric", "Viktor", "Viggo", "Vincent", "Volker",
        "Wade", "Waldric", "Warren", "Werner", "Wilfred", "Willem", "Wulfric", "Wyeth",
        "Xander", "Xavian", "Yann", "Yarrowen", "Yngvar", "Zander", "Zorin", "Zygmar"
    };
    private static readonly string[] FemaleNames =
    {
        "Alira", "Brina", "Calira", "Delia", "Elowen", "Fiora", "Gwenna", "Hestra",
        "Isara", "Jessa", "Kessa", "Lyra", "Mirelle", "Nerys", "Orla", "Petra",
        "Riona", "Selene", "Thalia", "Una", "Veyra", "Wynna", "Ylva", "Zella",
        "Adela", "Aella", "Ailis", "Althea", "Amara", "Anwen", "Arielle", "Astrid",
        "Beata", "Belia", "Berit", "Bess", "Blythe", "Breya", "Brigid", "Brynja",
        "Caelia", "Caitra", "Camilla", "Carina", "Cassia", "Celeste", "Cerys", "Clara",
        "Dahlia", "Daina", "Daphne", "Della", "Deryn", "Diana", "Diona", "Dorra",
        "Eira", "Elara", "Elin", "Elise", "Elora", "Enya", "Esme", "Evelin",
        "Fae", "Farah", "Faye", "Fenna", "Fianna", "Flora", "Freya", "Frieda",
        "Gaia", "Gemma", "Gillian", "Gisla", "Grace", "Gretta", "Gudrun", "Gwyneth",
        "Halla", "Hana", "Hanne", "Hazel", "Helena", "Hilda", "Hilde", "Honora",
        "Ida", "Ilona", "Imara", "Ingrid", "Iona", "Iris", "Isolde", "Ivana",
        "Jana", "Jasmine", "Jenna", "Jessamine", "Jora", "Josette", "Julia", "Junia",
        "Kaia", "Katla", "Keira", "Kelda", "Kira", "Klara", "Korra", "Kyra",
        "Lara", "Lavinia", "Lenora", "Leonie", "Liora", "Lissa", "Liv", "Lorna",
        "Maeve", "Maia", "Mara", "Marina", "Melia", "Mina", "Moira", "Myra",
        "Nadia", "Nella", "Nessa", "Neve", "Nina", "Nora", "Nyla", "Nymera",
        "Odette", "Olesia", "Olwen", "Ophelia", "Oriana", "Ottilie", "Ovidia", "Ozara",
        "Paloma", "Perla", "Phoebe", "Pia", "Piper", "Prisca", "Quella", "Quinna",
        "Raina", "Ravenna", "Reina", "Rhea", "Rika", "Rilla", "Roslyn", "Rowena",
        "Sabine", "Sanna", "Seraphia", "Sigrid", "Silja", "Solveig", "Soraya", "Sylvie",
        "Talia", "Tamara", "Tessa", "Thea", "Thyra", "Tirza", "Tova", "Trina",
        "Ulla", "Ursa", "Valeria", "Vera", "Vianna", "Viola", "Viveka", "Viona",
        "Wanda", "Willa", "Willow", "Winona", "Xandra", "Xenia", "Yara", "Ysolde",
        "Yuna", "Yvette", "Yvonne", "Zara", "Zelda", "Zinnia", "Zora", "Zylia"
    };
    private static readonly string[] DualSoulNames =
    {
        "Aven", "Briar", "Ciel", "Dusk", "Ember", "Fenn", "Gale", "Haven",
        "Iriel", "Joss", "Kest", "Lumen", "Mith", "Nyx", "Onyx", "Pax",
        "Rune", "Sable", "Thren", "Umber", "Vale", "Wren", "Yven", "Zephyr",
        "Aeris", "Alder", "Amren", "Arden", "Aris", "Ash", "Aspen", "Azure",
        "Bay", "Beck", "Birch", "Blair", "Blake", "Bloom", "Breeze", "Bryn",
        "Cairn", "Callen", "Cedar", "Cinder", "Cloud", "Cove", "Crow", "Cyan",
        "Dale", "Dawn", "Delta", "Devon", "Dew", "Dove", "Dream", "Dris",
        "Echo", "Eden", "Elan", "Ellery", "Elm", "Endell", "Eris", "Ever",
        "Fable", "Falcon", "Farin", "Fern", "Finch", "Flint", "Frost", "Fyre",
        "Garnet", "Glen", "Glyn", "Gray", "Greer", "Grove", "Gull", "Gwyn",
        "Hail", "Halcyon", "Halo", "Hart", "Heath", "Hollis", "Honor", "Hyssop",
        "Ibis", "Ice", "Indigo", "Ione", "Ira", "Isil", "Ivory", "Ivy",
        "Jade", "Jay", "Jem", "Jet", "Jordan", "Jules", "Juniper", "Justice",
        "Kai", "Kairn", "Keir", "Kel", "Kestrel", "Kit", "Lake", "Lark",
        "Leaf", "Linden", "Linn", "Lotus", "Lux", "Lyric", "Lynx", "Lys",
        "Mallow", "Maris", "Mars", "Mica", "Milan", "Mist", "Moon", "Moss",
        "Neri", "Night", "Nix", "Noel", "North", "Nova", "Nox", "Nym",
        "Oak", "Ocean", "Oleander", "Olive", "Opal", "Ori", "Oryn", "Owl",
        "Pearl", "Peregrin", "Phoenix", "Pine", "Plum", "Poe", "Quartz", "Quinn",
        "Rain", "Raven", "Reed", "Remi", "River", "Robin", "Rowan", "Rue",
        "Sage", "Salem", "Sand", "Scout", "Shade", "Sky", "Snow", "Sol",
        "Sorrel", "Sparrow", "Star", "Storm", "Sunny", "Swan", "Syl", "Tanis",
        "Tarin", "Thorn", "Tide", "Timber", "Topaz", "Trace", "True", "Twill",
        "Umbra", "Vail", "Vesper", "Vian", "Voss", "Wave", "West", "Winter",
        "Wisp", "Wolf", "Wynn", "Xen", "Yew", "Yori", "Zenith", "Zian"
    };

    private string[] nameChoices;
    private Image panel;
    private TMP_Text label;
    private TextInput input;
    private Color normalColor;

    public void SetNameInput(string gender)
    {
        nameChoices = gender switch
        {
            "male" => MaleNames,
            "female" => FemaleNames,
            "dualsoul" => DualSoulNames,
            _ => null
        };
    }

    public void Initialize(Image background, TMP_Text nameLabel, TextInput textInput)
    {
        panel = background;
        label = nameLabel;
        input = textInput;
        normalColor = label.color;
        panel.raycastTarget = true;
    }

    public void OnPointerEnter(PointerEventData pointer) => label.color = new Color32(243, 206, 140, 255);
    public void OnPointerExit(PointerEventData pointer) => label.color = normalColor;

    public void OnPointerClick(PointerEventData pointer)
    {
        if (pointer.button == PointerEventData.InputButton.Left && !pointer.dragging)
            input.AcceptStringInput(nameChoices == null
                ? "mm"
                : nameChoices[Random.Range(0, nameChoices.Length)]);
    }

    private void OnEnable()
    {
        if (panel != null)
            panel.raycastTarget = true;
    }

    private void OnDisable()
    {
        if (panel != null)
            panel.raycastTarget = false;
        if (label != null)
            label.color = normalColor;
    }
}
