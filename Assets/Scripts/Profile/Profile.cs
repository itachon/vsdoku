using System;
using UnityEngine;

namespace VSDoku
{
    /// <summary>Datos que el usuario escribe sobre sí mismo.</summary>
    [Serializable]
    public class UserData
    {
        public string nickname = "";
        public string fullName = "";
    }

    /// <summary>Rasgos del personaje. Cada campo es un índice dentro de las opciones de <see cref="AvatarParts"/>.</summary>
    [Serializable]
    public class AvatarConfig
    {
        public int sex, skin, face, eyes, eyeColor, brows, nose, mouth, ears, hair, hairColor, beard, glasses, outfit;
        public int body = 1, height = 1; // complexión y estatura medias

        // Vestuario (en «hat», «gloves» y «back» el 0 es «nada»). «outfit» es el color de la prenda de arriba.
        public int top, pattern, bottom, shoes, hat, gloves, back;
        public int bottomColor = 10, shoeColor = 11, hatColor = 2, gloveColor = 2, backColor = 3;

        public AvatarConfig Clone() => (AvatarConfig)MemberwiseClone();

        /// <summary>Deja todos los índices dentro de rango (datos antiguos o dañados).</summary>
        public AvatarConfig Clamp()
        {
            foreach (var p in AvatarParts.All) p.Set(this, Mathf.Clamp(p.Get(this), 0, p.Count - 1));
            return this;
        }

        public static AvatarConfig Random(System.Random rng)
        {
            var c = new AvatarConfig();
            foreach (var p in AvatarParts.All) p.Set(c, rng.Next(p.Count));
            if (c.sex == 1) c.beard = 0;
            if (rng.Next(3) > 0) c.glasses = 0;
            if (rng.Next(2) > 0) c.hat = 0;
            if (rng.Next(4) > 0) c.gloves = 0;
            if (rng.Next(3) > 0) c.back = 0;
            return c;
        }
    }

    /// <summary>Una característica editable: su nombre y sus opciones (por nombre o por color).</summary>
    public class AvatarPart
    {
        public string Name;
        public string[] Options; // null si la característica es un color
        public string[] Colors;  // null si la característica es una forma
        public bool Zoom = true; // las miniaturas muestran solo la cabeza
        public Func<AvatarConfig, int> Get;
        public Action<AvatarConfig, int> Set;
        public int Count => Options != null ? Options.Length : Colors.Length;
    }

    /// <summary>Un apartado del editor (una o dos características).</summary>
    public class AvatarCategory
    {
        public string Name;
        public AvatarPart[] Parts;
    }

    public static class AvatarParts
    {
        public static readonly string[] SkinColors = { "#FFE0C7", "#F7CBA4", "#E8B088", "#CC8E63", "#A86B45", "#7E4C30", "#573322" };
        public static readonly string[] HairColors = { "#1E1B1B", "#3D2A1E", "#6B4226", "#A0652F", "#D9A441", "#F1D58A", "#B5442A", "#9AA0A8", "#EDEDED", "#7C4DCC" };
        public static readonly string[] EyeColors = { "#3B2A20", "#7A5230", "#8A7B2E", "#3F7D4E", "#2F6FB0", "#6E7F8D" };
        public static readonly string[] OutfitColors = { "#4F6BED", "#0F9D8A", "#D9485F", "#F08C2E", "#7C4DCC", "#374151", "#EC7FB0", "#3E8E41",
                                                      "#F4F4F6", "#F2C531", "#33405C", "#2B3040", "#8B5E3C", "#29B6D8" };

        static AvatarPart Shape(string name, Func<AvatarConfig, int> get, Action<AvatarConfig, int> set, params string[] options)
            => new AvatarPart { Name = name, Options = options, Get = get, Set = set };

        static AvatarPart Tint(string name, Func<AvatarConfig, int> get, Action<AvatarConfig, int> set, string[] colors)
            => new AvatarPart { Name = name, Colors = colors, Get = get, Set = set };

        public static readonly AvatarPart Sex = Shape("Sexo", c => c.sex, (c, v) => c.sex = v, "Hombre", "Mujer");
        public static readonly AvatarPart Skin = Tint("Color de piel", c => c.skin, (c, v) => c.skin = v, SkinColors);
        public static readonly AvatarPart Face = Shape("Forma de cara", c => c.face, (c, v) => c.face = v, "Ovalada", "Redonda", "Cuadrada", "Alargada", "Corazón");
        public static readonly AvatarPart Eyes = Shape("Ojos", c => c.eyes, (c, v) => c.eyes = v, "Redondos", "Grandes", "Almendrados", "Pequeños", "Sonrientes", "Dormilones");
        public static readonly AvatarPart EyeColor = Tint("Color de ojos", c => c.eyeColor, (c, v) => c.eyeColor = v, EyeColors);
        public static readonly AvatarPart Brows = Shape("Cejas", c => c.brows, (c, v) => c.brows = v, "Suaves", "Rectas", "Gruesas", "Arqueadas", "Serias");
        public static readonly AvatarPart Nose = Shape("Nariz", c => c.nose, (c, v) => c.nose = v, "Pequeña", "Redonda", "Recta", "Ancha", "Respingada");
        public static readonly AvatarPart Mouth = Shape("Boca", c => c.mouth, (c, v) => c.mouth = v, "Sonrisa", "Risa", "Seria", "Labios", "Ladeada", "Sorpresa");
        public static readonly AvatarPart Ears = Shape("Orejas", c => c.ears, (c, v) => c.ears = v, "Medianas", "Pequeñas", "Grandes", "Salientes", "Puntiagudas");
        public static readonly AvatarPart Hair = Shape("Peinado", c => c.hair, (c, v) => c.hair = v, "Corto", "De lado", "Rizado", "Melena", "Largo", "Coleta", "Moño", "Calvo");
        public static readonly AvatarPart HairColor = Tint("Color de pelo", c => c.hairColor, (c, v) => c.hairColor = v, HairColors);
        public static readonly AvatarPart Beard = Shape("Barba", c => c.beard, (c, v) => c.beard = v, "Sin barba", "Bigote", "Perilla", "Corta", "Completa");
        public static readonly AvatarPart Glasses = Shape("Lentes", c => c.glasses, (c, v) => c.glasses = v, "Sin lentes", "Redondos", "Cuadrados", "De sol");
        public static readonly AvatarPart Body = Shape("Complexión", c => c.body, (c, v) => c.body = v, "Delgada", "Media", "Robusta", "Atlética");
        public static readonly AvatarPart Height = Shape("Estatura", c => c.height, (c, v) => c.height = v, "Baja", "Media", "Alta");
        public static readonly AvatarPart Top = Shape("Prenda", c => c.top, (c, v) => c.top = v, "Camiseta", "Manga larga", "Sudadera", "Chaqueta", "Deportiva", "Tirantes");
        public static readonly AvatarPart Outfit = Tint("Color", c => c.outfit, (c, v) => c.outfit = v, OutfitColors);
        public static readonly AvatarPart Pattern = Shape("Estampado", c => c.pattern, (c, v) => c.pattern = v, "Liso", "Franjas", "Rayas", "Lunares", "Cuadros");
        public static readonly AvatarPart Bottom = Shape("Prenda", c => c.bottom, (c, v) => c.bottom = v, "Pantalón", "Short", "Falda", "Buzo");
        public static readonly AvatarPart BottomColor = Tint("Color", c => c.bottomColor, (c, v) => c.bottomColor = v, OutfitColors);
        public static readonly AvatarPart Shoes = Shape("Calzado", c => c.shoes, (c, v) => c.shoes = v, "Zapatillas", "Botas", "Zapatos");
        public static readonly AvatarPart ShoeColor = Tint("Color", c => c.shoeColor, (c, v) => c.shoeColor = v, OutfitColors);
        public static readonly AvatarPart Hat = Shape("Gorros y accesorios", c => c.hat, (c, v) => c.hat = v, "Ninguno", "Gorra", "Visera", "De lana", "Audífonos", "Corona");
        public static readonly AvatarPart HatColor = Tint("Color", c => c.hatColor, (c, v) => c.hatColor = v, OutfitColors);
        public static readonly AvatarPart Gloves = Shape("Guantes", c => c.gloves, (c, v) => c.gloves = v, "Ninguno", "De boxeo", "De lana");
        public static readonly AvatarPart GloveColor = Tint("Color", c => c.gloveColor, (c, v) => c.gloveColor = v, OutfitColors);
        public static readonly AvatarPart Back = Shape("Espalda", c => c.back, (c, v) => c.back = v, "Nada", "Mochila", "Alas", "Capa");
        public static readonly AvatarPart BackColor = Tint("Color", c => c.backColor, (c, v) => c.backColor = v, OutfitColors);

        static AvatarParts()
        {
            Sex.Zoom = Body.Zoom = Height.Zoom = false;
        }

        public static readonly AvatarPart[] All =
            { Sex, Skin, Face, Eyes, EyeColor, Brows, Nose, Mouth, Ears, Hair, HairColor, Beard, Glasses, Body, Height,
              Top, Outfit, Pattern, Bottom, BottomColor, Shoes, ShoeColor, Hat, HatColor, Gloves, GloveColor, Back, BackColor };

        public static readonly AvatarCategory[] Categories =
        {
            Cat("Sexo", Sex), Cat("Cara", Face, Skin), Cat("Pelo", Hair, HairColor), Cat("Ojos", Eyes, EyeColor),
            Cat("Cejas", Brows), Cat("Nariz", Nose), Cat("Boca", Mouth), Cat("Orejas", Ears),
            Cat("Barba", Beard), Cat("Lentes", Glasses), Cat("Cuerpo", Body, Height),
        };

        /// <summary>Apartados del vestuario: prenda, color y (arriba) estampado.</summary>
        public static readonly AvatarCategory[] Wardrobe =
        {
            Cat("Arriba", Top, Outfit, Pattern), Cat("Abajo", Bottom, BottomColor), Cat("Calzado", Shoes, ShoeColor),
            Cat("Gorros", Hat, HatColor), Cat("Guantes", Gloves, GloveColor), Cat("Espalda", Back, BackColor),
        };

        /// <summary>Copia la ropa de un personaje a otro (cambiar la cara no cambia la ropa y viceversa).</summary>
        public static void CopyWardrobe(AvatarConfig from, AvatarConfig to)
        {
            foreach (var category in Wardrobe)
                foreach (var part in category.Parts) part.Set(to, part.Get(from));
        }

        static AvatarCategory Cat(string name, params AvatarPart[] parts) => new AvatarCategory { Name = name, Parts = parts };
    }

    /// <summary>Guarda el perfil en el dispositivo (PlayerPrefs, JSON).</summary>
    public static class ProfileStore
    {
        const string DataKey = "profile_data";
        const string AvatarKey = "profile_avatar";
        public const int MaxLength = 40;

        /// <summary>El usuario ya guardó algo suyo en este dispositivo.</summary>
        public static bool HasLocal => PlayerPrefs.HasKey(DataKey) || PlayerPrefs.HasKey(AvatarKey);

        public static UserData LoadData() => Load<UserData>(DataKey) ?? new UserData();

        public static void SaveData(UserData d)
        {
            d.nickname = Clean(d.nickname);
            d.fullName = Clean(d.fullName);
            Save(DataKey, d);
        }

        public static AvatarConfig LoadAvatar() => (Load<AvatarConfig>(AvatarKey) ?? new AvatarConfig()).Clamp();

        public static void SaveAvatar(AvatarConfig c) => Save(AvatarKey, c.Clamp());

        static string Clean(string s)
        {
            s = (s ?? "").Trim();
            return s.Length > MaxLength ? s.Substring(0, MaxLength) : s;
        }

        static T Load<T>(string key) where T : class
        {
            string json = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }

        static void Save(string key, object value)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(value));
            PlayerPrefs.Save();
        }
    }
}
