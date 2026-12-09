using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DijitalAjanda.Web.Controllers;

// Sıkça sorulan sorular (/Sss); giriş yapmadan da açılır
public class SssController : Controller
{
    private readonly IDestekServisi _destekServisi;

    public SssController(IDestekServisi destekServisi)
    {
        _destekServisi = destekServisi;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _destekServisi.SorulariGetirAsync());
    }
}
