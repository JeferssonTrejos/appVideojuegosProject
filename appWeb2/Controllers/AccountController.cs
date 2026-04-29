using appWeb2.Coll;
using appWeb2.Data;
using appWeb2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace appWeb2.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var rol = HttpContext.Session.GetInt32("idRol");

            if (rol == 1)
            {
                return RedirectToAction("Dashboard");
            }
            else if (rol == 2)
            {
                return RedirectToAction("JuegosVenta");
            }

            return RedirectToAction("Login");
        }

        public IActionResult Login()
        {
            return View();
        }



        [SessionAuthorize]
        public IActionResult Dashboard()
        {
            var rol = HttpContext.Session.GetInt32("idRol");
            if(rol != 1)
            {
                return RedirectToAction("JuegosVenta");
            }
            else
            {
                return View();
            }
            // Obtenemos la lista de videojuegos desde la base de datos
            //var listaVideojuegos = _context.Videojuegos.ToList();

            // Pasamos la lista a la vista
            //return View(listaVideojuegos);
        }

        public IActionResult ObtenerDatos(string categoria)
        {
            var query = from v in _context.Videojuegos
                        join c in _context.Categorias
                        on v.IdCategoria equals c.id
                        select new
                        {
                            NombreCategoria = c.categoria
                        };

            if (!string.IsNullOrEmpty(categoria))
            { query = query.Where(x => x.NombreCategoria == categoria); }

            var data = query
                .GroupBy(x => x.NombreCategoria)
                .Select(g => new
                {
                    categoria = g.Key,
                    cantidad = g.Count()
                })
                .ToList();

            return Json(data);
        }

        public async Task<IActionResult> DetalleVentas(DateTime? desde, DateTime? hasta, int pagina = 1)
        {
            int paginador = 10;

            var query = _context.detalle_compra
                    .Include(d => d.Compra)
                    .Include(c => c.Videojuegos)
                    .AsQueryable();
            if (desde.HasValue)
            {
                query = query.Where(d => d.fechaHoraTransaccion >= desde.Value);
            }
            if (hasta.HasValue)
            {
                query = query.Where(d => d.fechaHoraTransaccion<= hasta.Value);
            }

            var totalregistros = await query.CountAsync();

            var datos =  await query
                .OrderByDescending(d => d.fechaHoraTransaccion)
                .Skip((pagina - 1) * paginador)
                .Take(paginador)
                .Select(d => new VentaViewModel
                    {
                    IdCompra = d.idCompra,
                    VideoJuegosId = d.VideoJuegosId,
                    cantidad = d.cantidad,
                    total = d.total,
                    estadoCompra = d.estadoCompra,
                    fechaHoraTransaccion = d.fechaHoraTransaccion,
                    codigoTransaccion = d.codigoTransaccion
                }).ToListAsync();

            ViewBag.TotalPaginas = (int)Math.Ceiling((double)totalregistros/paginador);
            ViewBag.PaginaActual = pagina;
            ViewBag.Desde = desde;
            ViewBag.Hasta = hasta;

            return View(datos);

        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(Login model)
        {
            var user = _context.Usuarios
                .FirstOrDefault(u =>  u.Correo == model.Correo);

            if (user != null)
            {
                string saltedPassword = user.Salt + model.Password;

                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] inputBytes = Encoding.Unicode.GetBytes(saltedPassword);
                    byte[] hasBytes = sha256.ComputeHash(inputBytes);

                    Console.WriteLine("Salt DB: " + user.Salt);
                    Console.WriteLine("Password input: " + model.Password);
                    Console.WriteLine("Salted: " + (user.Salt + model.Password));

                    Console.WriteLine("Hash generado: " + Convert.ToBase64String(hasBytes));
                    Console.WriteLine("Hash DB: " + Convert.ToBase64String(user.Password));

                    if (hasBytes.SequenceEqual(user.Password)){
                        HttpContext.Session.SetString("usuario", user.Nombre);
                        HttpContext.Session.SetInt32("idRol", user.idRol);
                        HttpContext.Session.SetInt32("idUsuario", user.Id);

                        if (user.idRol == 1)
                        {
                            return RedirectToAction("Dashboard", "Account");
                        }
                        else if (user.idRol == 2)
                        {
                            return RedirectToAction("JuegosVenta", "Account");
                        }
                    }
                }
            }

            ViewBag.Error = "Credenciales incorrectas";
            return View();


        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
