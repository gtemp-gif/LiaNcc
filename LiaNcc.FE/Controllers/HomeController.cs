using System.Diagnostics;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using LiaNcc.FE.Models;
using LiaNcc.FE.Services.Interfaces;
using LiaNcc.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace LiaNcc.FE.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IApplicationLoggerService _appLogger;
        private readonly ISitePagesApiClient _sitePagesApi;
        private readonly IServicesApiClient _servicesApi;
        private readonly IVehiclesApiClient _vehiclesApi;
        private readonly IToursApiClient _toursApi;
        private readonly IPartnersApiClient _partnersApi;
        private readonly ICompanyApiClient _companyApi;
        private readonly IBookingsApiClient _bookingsApi;

        public HomeController(
            ILogger<HomeController> logger,
            IApplicationLoggerService applicationLogger,
            ISitePagesApiClient sitePagesApi,
            IServicesApiClient servicesApi,
            IVehiclesApiClient vehiclesApi,
            IToursApiClient toursApi,
            IPartnersApiClient partnersApi,
            ICompanyApiClient companyApi,
            IBookingsApiClient bookingsApi)
        {
            _logger = logger;
            _appLogger = applicationLogger;
            _sitePagesApi = sitePagesApi;
            _servicesApi = servicesApi;
            _vehiclesApi = vehiclesApi;
            _toursApi = toursApi;
            _partnersApi = partnersApi;
            _companyApi = companyApi;
            _bookingsApi = bookingsApi;
        }

        public async Task<IActionResult> Index()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("home", culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("CMS", "LoadHome", "Error loading CMS page", ex); }

            // 1. Carica i servizi "In Vetrina" (per le card visive della Home)
            try { model.FeaturedServices = await _servicesApi.GetFeaturedAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Services", "LoadFeatured", "Error loading services", ex); }

            // 2. Carica i servizi Attivi e filtra solo quelli Prenotabili (per la tendina del form)
            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("Services", "LoadActiveBookable", "Error loading bookable services", ex);
            }

            try { model.FeaturedVehicles = await _vehiclesApi.GetFeaturedAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Vehicles", "LoadFeatured", "Error loading vehicles", ex); }
            try { model.FeaturedTours = await _toursApi.GetFeaturedAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Tours", "LoadFeatured", "Error loading tours", ex); }
            try { model.Partners = await _partnersApi.GetActiveAsync(); } catch (Exception ex) { await _appLogger.LogErrorAsync("Partners", "LoadActive", "Error loading partners", ex); }
            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Company", "LoadProfile", "Error loading company profile", ex); }

            return View(model);
        }

        public async Task<IActionResult> Fleet()
        {
            var culture = CurrentCulture;
            var model = new FleetViewModel();

            try
            {
                model.Vehicles = await _vehiclesApi.GetActiveAsync(culture);
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("Vehicles", "LoadFleet", "Error loading vehicles", ex);
            }

            // Recupera i servizi attivi e prenotabili da usare nella modale di prenotazione
            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("Services", "LoadServicesForFleet", "Error loading bookable services for fleet", ex);
            }

            return View(model);
        }

        public async Task<IActionResult> Tours()
        {
            var culture = CurrentCulture;
            var model = new ToursViewModel();

            try { model.Tours = await _toursApi.GetActiveAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Tours", "LoadTours", "Error loading tours", ex); }

            return View(model);
        }

        public async Task<IActionResult> TourDetail(string slug)
        {
            var culture = CurrentCulture;
            Tour? tour = null;

            // 1. Chiamata originale: Recupera i dati base del tour
            try
            {
                tour = await _toursApi.GetDetailBySlugAsync(slug, culture);
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("Tours", "LoadTourDetail", $"Error loading tour {slug}", ex);
            }

            if (tour == null) return NotFound();

            // 2. NUOVA CHIAMATA: Recupera la galleria usando l'ID del tour
            try
            {
                var gallery = await _toursApi.GetTourGalleryAsync(tour.Id);

                if (gallery != null && gallery.Any())
                {
                    // Crea la lista se è null
                    tour.TourGalleryImages ??= new List<TourGalleryImage>();

                    // Incolla le immagini ricevute nell'oggetto Tour
                    foreach (var img in gallery)
                    {
                        tour.TourGalleryImages.Add(new TourGalleryImage
                        {
                            ImageUrl = img.ImageUrl,
                            SortOrder = img.SortOrder
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("Tours", "LoadTourGallery", $"Error loading gallery for tour {tour.Id}", ex);
            }

            var model = new TourDetailViewModel
            {
                Tour = tour
            };

            try
            {
                ViewData["PassengerOptions"] = await _bookingsApi.GetPassengerOptionsAsync(culture);
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("Bookings", "LoadPassengerOptions", "Error loading passenger options", ex);
            }

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet("ncc-matera")]
        public async Task<IActionResult> NccMatera()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("SEO", "LoadServicesForLandingPage", "Error loading bookable services", ex);
            }

            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch { }

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpGet("note-legali")]
        public IActionResult Legal()
        {
            return View();
        }

        [HttpGet("robots.txt")]
        public IActionResult Robots()
        {
            var sitemapUrl = $"{Request.Scheme}://{Request.Host}/sitemap.xml";
            var sb = new StringBuilder();
            sb.AppendLine("User-agent: *");
            sb.AppendLine("Allow: /");
            sb.AppendLine();
            sb.AppendLine($"Sitemap: {sitemapUrl}");

            return Content(sb.ToString(), "text/plain", Encoding.UTF8);
        }

        [HttpGet("sitemap.xml")]
        public async Task<IActionResult> Sitemap()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            XNamespace xhtml = "http://www.w3.org/1999/xhtml";

            var urlset = new XElement(ns + "urlset",
                new XAttribute(XNamespace.Xmlns + "xhtml", xhtml.NamespaceName)
            );

            // 1. Home Page alternates and entries
            var homeAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/" },
                { "en", $"{baseUrl}/?culture=en" },
                { "x-default", $"{baseUrl}/" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/", "daily", "1.0", homeAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/?culture=en", "daily", "1.0", homeAlternates));

            // 2. Fleet Page alternates and entries
            var fleetAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/Home/Fleet" },
                { "en", $"{baseUrl}/Home/Fleet?culture=en" },
                { "x-default", $"{baseUrl}/Home/Fleet" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/Home/Fleet", "weekly", "0.8", fleetAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/Home/Fleet?culture=en", "weekly", "0.8", fleetAlternates));

            // 3. Tours Page alternates and entries
            var toursAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/Home/Tours" },
                { "en", $"{baseUrl}/Home/Tours?culture=en" },
                { "x-default", $"{baseUrl}/Home/Tours" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/Home/Tours", "weekly", "0.8", toursAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/Home/Tours?culture=en", "weekly", "0.8", toursAlternates));

            // 4. Active Tours Detail pages
            try
            {
                var activeTours = await _toursApi.GetActiveAsync();
                if (activeTours != null)
                {
                    foreach (var tour in activeTours)
                    {
                        if (string.IsNullOrWhiteSpace(tour.Slug)) continue;

                        var tourAlternates = new Dictionary<string, string>
                        {
                            { "it", $"{baseUrl}/Home/TourDetail?slug={tour.Slug}" },
                            { "en", $"{baseUrl}/Home/TourDetail?slug={tour.Slug}&culture=en" },
                            { "x-default", $"{baseUrl}/Home/TourDetail?slug={tour.Slug}" }
                        };

                        urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/Home/TourDetail?slug={tour.Slug}", "weekly", "0.7", tourAlternates));
                        urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/Home/TourDetail?slug={tour.Slug}&culture=en", "weekly", "0.7", tourAlternates));
                    }
                }
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("SEO", "SitemapGeneration", "Error retrieving active tours for sitemap", ex);
            }

            // 5. Legal Page alternates and entries
            var legalAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/note-legali" },
                { "en", $"{baseUrl}/note-legali?culture=en" },
                { "x-default", $"{baseUrl}/note-legali" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/note-legali", "monthly", "0.3", legalAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/note-legali?culture=en", "monthly", "0.3", legalAlternates));

            // 6. NCC Matera Landing Page alternates and entries
            var nccMateraAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/ncc-matera" },
                { "en", $"{baseUrl}/ncc-matera?culture=en" },
                { "x-default", $"{baseUrl}/ncc-matera" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/ncc-matera", "weekly", "0.9", nccMateraAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/ncc-matera?culture=en", "weekly", "0.9", nccMateraAlternates));

            var doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), urlset);

            var settings = new XmlWriterSettings
            {
                Encoding = Encoding.UTF8,
                Indent = true,
                OmitXmlDeclaration = false
            };

            using (var stream = new System.IO.MemoryStream())
            {
                using (var writer = XmlWriter.Create(stream, settings))
                {
                    doc.Save(writer);
                }
                var xmlString = Encoding.UTF8.GetString(stream.ToArray());
                return Content(xmlString, "application/xml", Encoding.UTF8);
            }
        }

        private XElement CreateUrlElement(
            XNamespace ns,
            XNamespace xhtml,
            string loc,
            string changefreq,
            string priority,
            Dictionary<string, string> alternates)
        {
            var urlElement = new XElement(ns + "url",
                new XElement(ns + "loc", loc),
                new XElement(ns + "changefreq", changefreq),
                new XElement(ns + "priority", priority),
                new XElement(ns + "lastmod", DateTime.UtcNow.ToString("yyyy-MM-dd"))
            );

            foreach (var alt in alternates)
            {
                urlElement.Add(new XElement(xhtml + "link",
                    new XAttribute("rel", "alternate"),
                    new XAttribute("hreflang", alt.Key),
                    new XAttribute("href", alt.Value)
                ));
            }

            return urlElement;
        }
    }
}