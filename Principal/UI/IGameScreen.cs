// UI/IGameScreen.cs
namespace OxygenInDecrease.UI
{
    /// <summary>Contrato de las pantallas que participan en el bucle principal de actualización y dibujo.</summary>
    public interface IGameScreen
    {
        /// <summary>Procesa la entrada o actualiza el estado local del fotograma.</summary>
        void Update();
        /// <summary>Dibuja el contenido de la pantalla en el fotograma actual.</summary>
        void Draw();
    }
}