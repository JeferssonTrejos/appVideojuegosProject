using appWeb2.Coll;
using appWeb2.Data;
using appWeb2.Models;
using appWeb2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace appWeb2.Controllers
{
    public class PaypalController : Controller
    {
        private readonly AppDbContext  _context;
        private readonly PayPalService _paypalService;

        public PaypalController(AppDbContext context, PayPalService paypalService)
        {
            _context       = context;
            _paypalService = paypalService;
        }

        // ------------------------------------------------------------------ //
        //  POST /Paypal/CreateOrder?videojuegoId=X                            //
        //  Crea la orden en PayPal y redirige al usuario a la página de pago  //
        // ------------------------------------------------------------------ //
        [SessionAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(int videojuegoId)
        {
            var juego = await _context.Videojuegos.FindAsync(videojuegoId);
            if (juego == null) return NotFound();

            // Guardar en sesión para recuperarlo cuando PayPal redirija de vuelta
            HttpContext.Session.SetInt32("pendingVideojuegoId", videojuegoId);

            var returnUrl = Url.Action("CaptureOrder", "Paypal", null, Request.Scheme)!;
            var cancelUrl = Url.Action("Cancel",       "Paypal", null, Request.Scheme)!;

            var approvalUrl = await _paypalService.CreateOrderAsync(juego.Precio, returnUrl, cancelUrl);

            return Redirect(approvalUrl);
        }

        // ------------------------------------------------------------------ //
        //  GET /Paypal/CaptureOrder?token=ORDER_ID&PayerID=PAYER_ID           //
        //  PayPal redirige aquí tras la aprobación del usuario                //
        // ------------------------------------------------------------------ //
        public async Task<IActionResult> CaptureOrder(string token)
        {
            // Verificar que la sesión del usuario sigue activa
            var usuarioId = HttpContext.Session.GetInt32("idUsuario");
            if (usuarioId == null)
            {
                TempData["Error"] = "Tu sesión expiró durante el pago. Por favor inicia sesión e intenta nuevamente.";
                return RedirectToAction("Login", "Account");
            }

            // Recuperar el juego que se estaba comprando
            var videojuegoId = HttpContext.Session.GetInt32("pendingVideojuegoId");
            if (videojuegoId == null)
            {
                TempData["Error"] = "No se encontró el videojuego pendiente de pago.";
                return RedirectToAction("Index", "Home");
            }

            var juego = await _context.Videojuegos.FindAsync(videojuegoId.Value);
            if (juego == null)
            {
                TempData["Error"] = "El videojuego no existe.";
                return RedirectToAction("Index", "Home");
            }

            // Capturar el pago en PayPal
            var (status, transactionId) = await _paypalService.CaptureOrderAsync(token);

            if (status != "COMPLETED")
            {
                TempData["Error"] = $"El pago no fue completado. Estado: {status}";
                return RedirectToAction("Cancel");
            }

            // Registrar la compra en la base de datos
            var compra = new Compra
            {
                FechaCompra = DateTime.Now,
                UsuarioId   = usuarioId.Value
            };
            _context.Compras.Add(compra);
            await _context.SaveChangesAsync();

            var detalle = new DetalleCompra
            {
                VideoJuegosId        = juego.Id,
                cantidad             = 1,
                total                = juego.Precio,
                estadoCompra         = "COMPLETED",
                fechaHoraTransaccion = DateTime.UtcNow,
                codigoTransaccion    = transactionId,
                idCompra             = compra.Id
            };
            _context.detalle_compra.Add(detalle);
            await _context.SaveChangesAsync();

            // Limpiar la sesión temporal del videojuego pendiente
            HttpContext.Session.Remove("pendingVideojuegoId");

            // Pasar los datos a la vista de éxito
            TempData["JuegoTitulo"]   = juego.Titulo;
            TempData["Monto"]         = juego.Precio.ToString("F2");
            TempData["TransactionId"] = transactionId;

            return RedirectToAction("Success");
        }

        // ------------------------------------------------------------------ //
        //  GET /Paypal/Success                                                 //
        //  Muestra la confirmación de compra                                  //
        // ------------------------------------------------------------------ //
        public IActionResult Success()
        {
            // Si llegan directamente sin pasar por CaptureOrder, redirigir al inicio
            if (TempData["TransactionId"] == null)
                return RedirectToAction("Index", "Home");

            ViewBag.JuegoTitulo   = TempData["JuegoTitulo"];
            ViewBag.Monto         = TempData["Monto"];
            ViewBag.TransactionId = TempData["TransactionId"];

            return View();
        }

        // ------------------------------------------------------------------ //
        //  GET /Paypal/Cancel                                                  //
        //  PayPal redirige aquí si el usuario cancela el pago                 //
        // ------------------------------------------------------------------ //
        public IActionResult Cancel()
        {
            HttpContext.Session.Remove("pendingVideojuegoId");
            TempData["Warning"] = "El pago fue cancelado. Puedes intentarlo de nuevo cuando quieras.";
            return RedirectToAction("Index", "Home");
        }
    }
}
