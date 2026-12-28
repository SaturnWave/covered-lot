using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace CoveredLot.Client
{
    /// <summary>What a piece of the game's own Java says its answers to (<see cref="JavaPiece{TAnswer}"/>), which Android calls on its main thread.</summary>
    internal sealed class JavaListener : AndroidJavaProxy
    {
        private readonly Action<string> _heard;

        /// <param name="javaInterface">The interface it is for Java, which has the one method.</param>
        /// <param name="heard">Takes each answer, on Android's main thread.</param>
        public JavaListener(string javaInterface, Action<string> heard)
            : base(javaInterface) => _heard = heard;

        /// <summary>Java calls it by this name, the one its interface gives it.</summary>
        [Preserve]
        public void said(string answer) => _heard(answer);
    }
}
