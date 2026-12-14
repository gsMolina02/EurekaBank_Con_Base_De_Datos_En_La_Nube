using System.Globalization;
using CLIMOV_EurekaBank_SOAPDOTNET_GR08.Models.Mashup;
using CLIMOV_EurekaBank_SOAPDOTNET_GR08.Services.Mashup;
using Microsoft.Maui.Controls.Shapes;

namespace CLIMOV_EurekaBank_SOAPDOTNET_GR08.Views.Mashup
{
    /// <summary>Datos de la sesion que comparten las pantallas del MASHUP.</summary>
    public sealed class MashupContexto
    {
        public MashupContexto(MainFlyoutPage flyout, string usuario, PerfilDto perfil)
        {
            Flyout = flyout;
            Usuario = usuario;
            Perfil = perfil;
        }

        public MainFlyoutPage Flyout { get; }
        public string Usuario { get; }
        public PerfilDto Perfil { get; }
        public MashupApi Api { get; } = new();
    }

    /// <summary>Base de las pantallas MASHUP: cabecera azul con menu (☰) y recarga (↻), mismo estilo que la app.</summary>
    public abstract class MashupPage : ContentPage
    {
        protected readonly MashupContexto Ctx;
        protected readonly VerticalStackLayout Cuerpo = new() { Padding = new Thickness(16, 14), Spacing = 12 };
        private readonly ActivityIndicator _cargando = new() { Color = Color.FromArgb("#1565C0"), IsVisible = false };

        protected MashupPage(MashupContexto ctx, string titulo)
        {
            Ctx = ctx;
            Title = titulo;
            BackgroundColor = Color.FromArgb("#F8F9FA");
            NavigationPage.SetHasNavigationBar(this, false);

            _desplazable = new ScrollView { Content = Cuerpo };
            _raiz = new Grid
            {
                RowDefinitions = { new RowDefinition(56), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
                Children =
                {
                    Cabecera(titulo).Row(0),
                    _cargando.Row(1),
                    _desplazable.Row(2)
                }
            };
            Content = _raiz;
        }

        private readonly Grid _raiz;
        private readonly ScrollView _desplazable;

        /// <summary>Sustituye el cuerpo desplazable por una vista propia (p. ej. un WebView a pantalla completa).</summary>
        protected void ReemplazarCuerpo(View vista)
        {
            _raiz.Children.Remove(_desplazable);
            _raiz.Children.Add(vista.Row(2));
        }

        /// <summary>Recarga de datos (boton ↻). Por defecto no hace nada.</summary>
        protected virtual Task RecargarAsync() => Task.CompletedTask;

        private Grid Cabecera(string titulo)
        {
            var grid = new Grid
            {
                BackgroundColor = Color.FromArgb("#1565C0"),
                Padding = new Thickness(12, 0),
                ColumnDefinitions = { new ColumnDefinition(48), new ColumnDefinition(GridLength.Star), new ColumnDefinition(48) }
            };
            var menu = new Button { Text = "☰", BackgroundColor = Colors.Transparent, TextColor = Colors.White, FontSize = 24, WidthRequest = 48 };
            menu.Clicked += (s, e) => Ctx.Flyout.IsPresented = !Ctx.Flyout.IsPresented;
            var recargar = new Button { Text = "↻", BackgroundColor = Colors.Transparent, TextColor = Colors.White, FontSize = 24, WidthRequest = 48 };
            recargar.Clicked += async (s, e) => await EjecutarAsync(RecargarAsync);
            grid.Add(menu, 0, 0);
            grid.Add(new Label
            {
                Text = titulo,
                TextColor = Colors.White,
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }, 1, 0);
            grid.Add(recargar, 2, 0);
            return grid;
        }

        /// <summary>Ejecuta una accion mostrando el indicador y convirtiendo los errores en un aviso.</summary>
        protected async Task EjecutarAsync(Func<Task> accion)
        {
            _cargando.IsVisible = _cargando.IsRunning = true;
            try
            {
                await accion();
            }
            catch (MashupApiException ex)
            {
                await DisplayAlert(TituloError(ex.Status), ex.Message, "Aceptar");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "Aceptar");
            }
            finally
            {
                _cargando.IsVisible = _cargando.IsRunning = false;
            }
        }

        protected static string TituloError(int status) => status switch
        {
            400 => "Operación no válida",
            403 => "Operación no permitida",
            404 => "No encontrado",
            503 => "Servidor no disponible",
            _ => "Error del servidor"
        };

        protected void Ir(Page pagina) => Ctx.Flyout.NavigateTo(pagina);

        // ------------------------------------------------------------ Controles con el estilo de la app

        public static Border Tarjeta(params View[] hijos)
        {
            var stack = new VerticalStackLayout { Spacing = 6 };
            foreach (var h in hijos) stack.Children.Add(h);
            return new Border
            {
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#BBDEFB"),
                StrokeThickness = 1,
                Padding = 14,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = stack
            };
        }

        public static Label Titulo(string texto) =>
            new() { Text = texto, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#1565C0") };

        public static Label Texto(string texto, double tamano = 14, string color = "#212121", bool negrita = false) =>
            new() { Text = texto, FontSize = tamano, TextColor = Color.FromArgb(color), FontAttributes = negrita ? FontAttributes.Bold : FontAttributes.None };

        public static Button Boton(string texto, string color = "#1565C0", string colorTexto = "#FFFFFF") =>
            new()
            {
                Text = texto,
                BackgroundColor = Color.FromArgb(color),
                TextColor = Color.FromArgb(colorTexto),
                CornerRadius = 10,
                FontAttributes = FontAttributes.Bold,
                HeightRequest = 46
            };

        public static Entry Campo(string placeholder, Keyboard? teclado = null) =>
            new()
            {
                Placeholder = placeholder,
                Keyboard = teclado ?? Keyboard.Default,
                TextColor = Color.FromArgb("#212121"),
                PlaceholderColor = Color.FromArgb("#9E9E9E"),
                FontSize = 14
            };

        public static Picker Selector(string titulo) =>
            new() { Title = titulo, TextColor = Color.FromArgb("#212121"), TitleColor = Color.FromArgb("#757575"), FontSize = 14 };

        public static string Dinero(decimal valor, string moneda = "USD") =>
            $"{valor.ToString("N2", CultureInfo.CurrentCulture)} {moneda}";

        public static string Fecha(DateTime utc) =>
            utc == DateTime.MinValue ? "" : DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture);

        public static string ColorEstado(string estado) => (estado ?? "").ToUpperInvariant() switch
        {
            "PAGADA" or "CONFIRMADO" or "ACTIVO" => "#2E7D32",
            "PENDIENTE" => "#E65100",
            _ => "#C62828"
        };
    }
}
