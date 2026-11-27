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
    }
}
