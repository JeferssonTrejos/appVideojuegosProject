using appWeb2.Data;
using appWeb2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace appWeb2.Controllers
{
    public class VideojuegosController : Controller
    {
        private readonly AppDbContext _context;
        public VideojuegosController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string searchString)
        {
            var juegosQuery = from v in _context.Videojuegos
                              select v;

            if (!string.IsNullOrEmpty(searchString))
            {
                juegosQuery = juegosQuery.Where(v => v.Categoria == searchString);
            }

            ViewData["currentFilter"] = searchString;
            return View(await juegosQuery.ToListAsync());
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Videojuegos juego, IFormFile archivoImagen)
        {
            // if (!ModelState.IsValid)
            // {
            //     return View(juego);
            // }

            if (archivoImagen != null && archivoImagen.Length > 0)
            {
                var nombreArchivo = Guid.NewGuid().ToString() + Path.GetExtension(archivoImagen.FileName);

                var ruta = Path.Combine(Directory.GetCurrentDirectory(),
                    "wwwroot/imagenes", nombreArchivo
                    );
                using (var stream = new FileStream(ruta, FileMode.Create))
                {
                    await archivoImagen.CopyToAsync(stream);
                }
                juego.imagen = "/imagenes/" + nombreArchivo;
            }
            _context.Videojuegos.Add(juego);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var videojuego = await _context.Videojuegos.FindAsync(id);
            if (videojuego == null) return NotFound();

            return View(videojuego);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Videojuegos videojuego, IFormFile archivoImagen)
        {
            if (id != videojuego.Id) return NotFound();

            var juegoDB = await _context.Videojuegos.FindAsync(id);

            if (juegoDB == null) return NotFound();

            // if (!ModelState.IsValid)
            // {
                juegoDB.Titulo = videojuego.Titulo;
                juegoDB.Precio = videojuego.Precio;
                juegoDB.Categoria = videojuego.Categoria;
                juegoDB.Descripcion = videojuego.Descripcion;
                juegoDB.EnPromocion = videojuego.EnPromocion;
                juegoDB.FechaRegistro = videojuego.FechaRegistro;
                juegoDB.EdadMinima = videojuego.EdadMinima;

                if (archivoImagen != null && archivoImagen.Length > 0)
                {
                    if (!string.IsNullOrEmpty(juegoDB.imagen))
                    {
                        var rutaAnterior = Path.Combine(
                            Directory.GetCurrentDirectory(),
                            "wwwroot",
                            juegoDB.imagen.TrimStart('/')
                    );
                    if (System.IO.File.Exists(rutaAnterior))
                        System.IO.File.Delete(rutaAnterior);
                    }

                    var nombreArchivo =  Guid.NewGuid().ToString()+Path.GetExtension(archivoImagen.FileName);

                    var rutaNueva = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot/imagenes", 
                        nombreArchivo
                        );
                    using (var stream = new FileStream(rutaNueva, FileMode.Create))
                    {
                        await archivoImagen.CopyToAsync(stream);
                    }
                    juegoDB.imagen = "/imagenes/" + nombreArchivo;
                }
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", "Home");
            // }
            // return View(juegoDB);
        }


        // GET: Videojuegos/Categories
        public async Task<IActionResult> Categories()
        {
            var categorias = await _context.Videojuegos
                .Select(v => v.Categoria)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            return View(categorias);
        }

        // GET: Videojuegos/LatestVideogames
        public async Task<IActionResult> LatestVideogames()
        {
            var ultimosJuegos = await _context.Videojuegos
                .OrderByDescending(v => v.FechaRegistro)
                .Take(15)
                .ToListAsync();

            return View(ultimosJuegos);
        }

        // GET: Videojuegos/PromoVideogames
        public async Task<IActionResult> PromoVideogames()
        {
            var juegosPromo = await _context.Videojuegos
                .Where(v => v.EnPromocion)
                .ToListAsync();

            return View(juegosPromo);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var videojuego = await _context.Videojuegos.FirstOrDefaultAsync(m => m.Id == id);

            if (videojuego == null) return NotFound();

            return View(videojuego);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var videojuego = await _context.Videojuegos.FindAsync(id);

            if (videojuego != null)
            {
                _context.Videojuegos.Remove(videojuego);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
