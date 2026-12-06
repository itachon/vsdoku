namespace VSDoku
{
    /// <summary>Objeto del plano. Walkable = una persona puede estar encima (silla, alfombra…).</summary>
    public class MurdokuObject
    {
        public readonly string Label, Phrase;
        public readonly bool Walkable;

        public MurdokuObject(string label, string phrase, bool walkable)
        {
            Label = label; Phrase = phrase; Walkable = walkable;
        }

        /// <summary>Nombre del icono en Resources/Murdoku/Objects: la etiqueta en minúsculas y sin acentos.</summary>
        public string IconName => Label.ToLowerInvariant()
            .Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u');
    }

    /// <summary>Las 10 ambientaciones: cada una es una variación en cada nivel.</summary>
    public class MurdokuScenario
    {
        public string Title, Story, Victim;
        public string[] Rooms;  // al menos 6, con artículo
        public string[] People; // al menos 8, con iniciales distintas
        public MurdokuObject[] Objects; // 2 transitables y 2 que ocupan la casilla

        static MurdokuObject Seat(string label, string phrase) => new MurdokuObject(label, phrase, true);
        static MurdokuObject Solid(string label, string phrase) => new MurdokuObject(label, phrase, false);

        static MurdokuScenario S(string title, string story, string victim, string rooms, string people,
                                 params MurdokuObject[] objects)
            => new MurdokuScenario
            {
                Title = title, Story = story, Victim = victim,
                Rooms = rooms.Split('|'), People = people.Split('|'), Objects = objects
            };

        public static readonly MurdokuScenario[] All =
        {
            S("La mansión Blackwood", "El conde no llegó al brindis de medianoche.", "Víctor",
              "la biblioteca|el comedor|la cocina|el salón|el invernadero|el estudio",
              "Ana|Bruno|Carla|Diego|Elena|Fabián|Gloria|Hugo",
              Seat("Silla", "una silla"), Seat("Alfombra", "una alfombra"), Solid("Mesa", "una mesa"), Solid("Planta", "una planta")),

            S("Crimen en el colegio", "El director apareció sin vida tras la reunión de padres.", "Vicente",
              "el aula|el gimnasio|la sala de profesores|el comedor|el laboratorio|la biblioteca",
              "Alma|Benito|Clara|David|Esther|Félix|Gema|Héctor",
              Seat("Pupitre", "un pupitre"), Seat("Colchoneta", "una colchoneta"), Solid("Pizarra", "una pizarra"), Solid("Armario", "un armario")),

            S("Turno de noche", "En el hospital, el jefe de cirugía no contesta al busca.", "Valentina",
              "el quirófano|la recepción|la farmacia|la sala de espera|la habitación 12|la cafetería",
              "Adrián|Berta|César|Dolores|Emilio|Fátima|Gonzalo|Helena",
              Seat("Camilla", "una camilla"), Seat("Sillón", "un sillón"), Solid("Vitrina", "una vitrina"), Solid("Monitor", "un monitor")),

            S("Misterio en alta mar", "El armador del crucero no volvió de su paseo.", "Valerio",
              "la cubierta|el puente|el camarote|la bodega|el casino|el restaurante",
              "Amparo|Boris|Celia|Dante|Eva|Fermín|Greta|Hilario",
              Seat("Tumbona", "una tumbona"), Seat("Taburete", "un taburete"), Solid("Barril", "un barril"), Solid("Ancla", "un ancla")),

            S("El museo cerrado", "La conservadora yace junto a una sala sin alarma.", "Violeta",
              "la sala egipcia|la pinacoteca|el archivo|el vestíbulo|la tienda|el taller",
              "Andrés|Blanca|Ciro|Delia|Ernesto|Flora|Gaspar|Inés",
              Seat("Banco", "un banco"), Seat("Tapiz", "un tapiz"), Solid("Estatua", "una estatua"), Solid("Vasija", "una vasija")),

            S("Última función", "El telón subió y el primer actor no se levantó.", "Vladimir",
              "el escenario|el camerino|el palco|el foso|la taquilla|el vestuario",
              "Aurora|Baltasar|Cecilia|Damián|Elisa|Fausto|Gala|Horacio",
              Seat("Butaca", "una butaca"), Seat("Tarima", "una tarima"), Solid("Piano", "un piano"), Solid("Espejo", "un espejo")),

            S("Camping Los Pinos", "La hoguera se apagó y falta el guarda.", "Vera",
              "el claro|el embarcadero|la cabaña|el bosque|el merendero|las duchas",
              "Aitor|Bea|Carlos|Dana|Eric|Fina|Guille|Irene",
              Seat("Hamaca", "una hamaca"), Seat("Manta", "una manta"), Solid("Árbol", "un árbol"), Solid("Tienda", "una tienda de campaña")),

            S("Expreso de medianoche", "El tren se detuvo en la nieve con un pasajero menos.", "Vasili",
              "el vagón comedor|la locomotora|el coche cama|el equipaje|el salón bar|el correo",
              "Agatha|Barón|Condesa|Doctor|Embajador|Fotógrafa|General|Heredera",
              Seat("Litera", "una litera"), Seat("Asiento", "un asiento"), Solid("Baúl", "un baúl"), Solid("Lámpara", "una lámpara")),

            S("Estación orbital", "El comandante dejó de transmitir durante el eclipse.", "Vega",
              "el módulo de mando|el huerto|el laboratorio|la esclusa|los dormitorios|la enfermería",
              "Altair|Bellatrix|Cástor|Deneb|Electra|Fénix|Giedi|Hydra",
              Seat("Cápsula", "una cápsula"), Seat("Silla", "una silla"), Solid("Consola", "una consola"), Solid("Tanque", "un tanque")),

            S("Banquete en el castillo", "El rey probó la copa y no hubo segundo plato.", "Vermudo",
              "el salón del trono|la armería|las cocinas|la capilla|el torreón|las caballerizas",
              "Aldonza|Bernardo|Constanza|Dulce|Enrique|Fadrique|Guiomar|Isabel",
              Seat("Trono", "un trono"), Seat("Alfombra", "una alfombra"), Solid("Armadura", "una armadura"), Solid("Cofre", "un cofre")),
        };
    }
}
