using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What is left of the block build's switches (its loop and screens are gone): the flags the shared block fight and
    /// item code still read.
    /// </summary>
    public static class BlockMode
    {
        public static bool On = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-blocks");

        /// <summary>
        /// Fights a map starts are block fights (MapFight.Screen; those it cannot show yet stay turn-based). Off: the old
        /// fight everywhere (the cheat menu's "Old fights", bots and tools). Not saved.
        /// </summary>
        public static bool Fights = true;

        /// <summary>Pocket or Board for the Special, as last switched (a road starts with it).</summary>
        public static bool Board;
    }
}
