using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// The two word lists behind the players' names (Q101): <see cref="LeagueName"/> holds two numbers, and the phone shows
    /// each list's word at the number modulo the list's length, so "Quiet Marten". No name is text that a player typed, so
    /// nothing needs a filter; the words themselves are chosen with care: no insult or slang, no plain colour of skin, no
    /// animal that is used to call a person names. Each is short enough that a pair stands in the league's row beside a sign
    /// and a tag. From the release on, both lengths are final: another length gives every player another name.
    /// </summary>
    public static class NameWords
    {
        /// <summary>How the animal is.</summary>
        public static ReadOnlyArray<string> First { get; } = ReadOnlyArray.Of(
            "Able", "Agile", "Airy", "Alert", "Amber", "Ample", "Arctic", "Ardent", "Astral", "Avid", "Azure", "Balmy",
            "Bold", "Bonny", "Brave", "Breezy", "Bright", "Brisk", "Bronze", "Calm", "Candid", "Canny", "Caring",
            "Casual", "Cedar", "Cheery", "Chilly", "Chirpy", "Civil", "Classy", "Clean", "Clear", "Clever", "Cloudy",
            "Cobalt", "Comfy", "Cool", "Copper", "Coral", "Cosy", "Crisp", "Cubic", "Dainty", "Dandy", "Dapper", "Daring",
            "Deft", "Dewy", "Direct", "Dusty", "Eager", "Early", "Elated", "Elfin", "Epic", "Even", "Exact", "Fabled",
            "Fair", "Fancy", "Fiery", "Fine", "Fizzy", "Fleet", "Floral", "Fluent", "Fluffy", "Flying", "Foggy", "Fond",
            "Frank", "Free", "Fresh", "Frosty", "Fuzzy", "Gallant", "Genial", "Gentle", "Giddy", "Gifted", "Gilded",
            "Glad", "Glossy", "Golden", "Good", "Grand", "Grassy", "Happy", "Hardy", "Hazel", "Hearty", "Heroic",
            "Hidden", "Honest", "Icy", "Ideal", "Indigo", "Jaunty", "Jazzy", "Jolly", "Jovial", "Joyful", "Jumpy", "Keen",
            "Kind", "Kindly", "Leafy", "Light", "Lilac", "Lilting", "Lively", "Lofty", "Loyal", "Lucid", "Lucky", "Lunar",
            "Magic", "Maple", "Marine", "Mellow", "Merry", "Mighty", "Minty", "Misty", "Mossy", "Mystic", "Neat", "Nifty",
            "Nimble", "Noble", "Novel", "Oaken", "Opal", "Patient", "Pearly", "Peppy", "Placid", "Plucky", "Poetic",
            "Polar", "Polite", "Prime", "Proud", "Quick", "Quiet", "Quirky", "Rainy", "Rapid", "Rare", "Ready", "Regal",
            "Rising", "Rocky", "Rosy", "Royal", "Ruby", "Rustic", "Salty", "Sandy", "Savvy", "Secret", "Serene", "Sharp",
            "Shiny", "Silent", "Silky", "Silver", "Sleek", "Sleepy", "Smart", "Snug", "Solar", "Solid", "Sonic", "Sporty",
            "Spry", "Stable", "Starry", "Steady", "Stellar", "Stoic", "Stormy", "Strong", "Sturdy", "Subtle", "Sunlit",
            "Sunny", "Super", "Superb", "Sure", "Swift", "Tawny", "Tidal", "Tidy", "Timely", "Topaz", "True", "Trusty",
            "Unique", "Upbeat", "Valiant", "Velvet", "Vibrant", "Violet", "Vital", "Vivid", "Vocal", "Warm", "Wary",
            "Wavy", "Willing", "Wily", "Windy", "Winter", "Wise", "Witty", "Worthy", "Zany", "Zesty", "Zippy");

        /// <summary>The animal.</summary>
        public static ReadOnlyArray<string> Second { get; } = ReadOnlyArray.Of(
            "Addax", "Alpaca", "Argali", "Auk", "Avocet", "Badger", "Barbet", "Bee", "Beetle", "Bilby", "Bison",
            "Bittern", "Bobcat", "Bongo", "Bonito", "Brant", "Bream", "Bunting", "Canary", "Caracal", "Carp", "Cicada",
            "Civet", "Colt", "Condor", "Corgi", "Crab", "Crane", "Cricket", "Cub", "Curlew", "Cygnet", "Dace", "Deer",
            "Dipper", "Dolphin", "Dove", "Dunlin", "Eagle", "Eaglet", "Eel", "Egret", "Eider", "Eland", "Elk", "Emu",
            "Ermine", "Falcon", "Fawn", "Fennec", "Ferret", "Finch", "Firefly", "Foal", "Fossa", "Fox", "Fulmar",
            "Gazelle", "Gecko", "Genet", "Giraffe", "Gnu", "Godwit", "Gosling", "Grebe", "Gull", "Guppy", "Hake",
            "Halibut", "Hare", "Harrier", "Hawk", "Hen", "Heron", "Herring", "Hornet", "Ibex", "Ibis", "Iguana", "Impala",
            "Jaguar", "Jay", "Jerboa", "Joey", "Kakapo", "Kea", "Kestrel", "Kinglet", "Kite", "Kitten", "Koala", "Koi",
            "Kudu", "Lamb", "Lark", "Leveret", "Linnet", "Lion", "Llama", "Lobster", "Loris", "Lory", "Lynx", "Macaw",
            "Magpie", "Mallard", "Manta", "Mantis", "Mara", "Marlin", "Marmot", "Marten", "Mayfly", "Merlin", "Mink",
            "Mole", "Moose", "Moth", "Murre", "Nene", "Newt", "Nilgai", "Nyala", "Ocelot", "Okapi", "Olm", "Orca",
            "Oribi", "Oriole", "Oryx", "Osprey", "Otter", "Owl", "Owlet", "Oyster", "Paca", "Panda", "Parrot", "Pelican",
            "Perch", "Petrel", "Pika", "Pintail", "Pipit", "Plover", "Pony", "Puffin", "Puma", "Pup", "Puppy", "Quail",
            "Quetzal", "Quoll", "Rabbit", "Raven", "Ray", "Rhea", "Robin", "Roller", "Rook", "Ruff", "Sable", "Saiga",
            "Salmon", "Scallop", "Seal", "Serin", "Serval", "Shad", "Shark", "Shrike", "Siskin", "Skate", "Skua",
            "Skylark", "Smew", "Snail", "Squid", "Starling", "Stilt", "Stoat", "Stork", "Swan", "Tahr", "Takin", "Tapir",
            "Tarpon", "Tench", "Tern", "Tetra", "Tiger", "Toucan", "Triton", "Trogon", "Tuna", "Turaco", "Turbot",
            "Turtle", "Veery", "Vicuna", "Vireo", "Vole", "Wagtail", "Wapiti", "Wigeon", "Wolf", "Wren", "Xerus", "Yak",
            "Zander", "Zebra", "Zebu");

        /// <summary>The list's word at this number, which may be past the list's end: it goes round.</summary>
        internal static string At(ReadOnlyArray<string> words, int number) => words[number % words.Count];
    }
}
