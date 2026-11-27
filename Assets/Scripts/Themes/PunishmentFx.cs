using System;
using System.Collections.Generic;
using UnityEngine;

namespace VSDoku
{
    /// <summary>Lo que el juego entrega al tema para animar un castigo ya aplicado.</summary>
    public class PunishmentFx
    {
        public PunishmentKind Kind;
        public Punishment Punishment;
        public List<int> Cells;       // casillas que el castigo vació
        public List<int> PrevValues;  // valor de cada casilla de Cells antes del castigo
        public bool Blind;            // tablero oculto activo (no delatar Cells)
        public float AddedSeconds;    // segundos sumados al cronómetro por el castigo
        public RectTransform Board, FxLayer, Keypad, Timer;
        public Func<int, Vector2> CellPos; // centro de la casilla en coordenadas de FxLayer
        public Action<AudioClip> Play;
        public MonoBehaviour Host;
        public Func<bool> StillLocked;
        public Func<bool> StillBlind;
        public CellLook[] PrevLook;   // aspecto de las 81 casillas justo antes del castigo (null en el fin de «letras»)
    }

    /// <summary>Lo que mostraba una casilla: número (texto, color, fuente), fondo y notas visibles.</summary>
    public struct CellLook
    {
        public string Text;
        public Color Color, Bg;
        public Font Font;
        public int Notes; // máscara de notas visibles (bit n = nota n)
    }
}
