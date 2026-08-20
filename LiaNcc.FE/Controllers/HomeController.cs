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

        [HttpGet("")]
        [HttpGet("en")]
        [HttpGet("Home/Index")]
        [HttpGet("Home")]
        public async Task<IActionResult> Index()
        {
            var culture = CurrentCulture;
            var path = Request.Path.Value ?? "";

            // 301 Permanent Redirect for legacy paths
            if (path.StartsWith("/Home/Index", StringComparison.OrdinalIgnoreCase) ||
                path.Equals("/Home", StringComparison.OrdinalIgnoreCase))
            {
                var target = culture == "en" ? "/en" : "/";
                return RedirectPermanent(target);
            }

            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("home", culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("CMS", "LoadHome", "Error loading CMS page", ex); }
            try { model.FeaturedServices = await _servicesApi.GetFeaturedAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Services", "LoadFeatured", "Error loading services", ex); }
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

        [HttpGet("flotta")]
        [HttpGet("en/fleet")]
        [HttpGet("Home/Fleet")]
        public async Task<IActionResult> Fleet()
        {
            var culture = CurrentCulture;
            var path = Request.Path.Value ?? "";

            if (path.StartsWith("/Home/Fleet", StringComparison.OrdinalIgnoreCase))
            {
                var target = culture == "en" ? "/en/fleet" : "/flotta";
                return RedirectPermanent(target);
            }

            var model = new FleetViewModel();

            try { model.Vehicles = await _vehiclesApi.GetActiveAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Vehicles", "LoadFleet", "Error loading vehicles", ex); }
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

        [HttpGet("tour")]
        [HttpGet("en/tours")]
        [HttpGet("Home/Tours")]
        public async Task<IActionResult> Tours()
        {
            var culture = CurrentCulture;
            var path = Request.Path.Value ?? "";

            if (path.StartsWith("/Home/Tours", StringComparison.OrdinalIgnoreCase))
            {
                var target = culture == "en" ? "/en/tours" : "/tour";
                return RedirectPermanent(target);
            }

            var model = new ToursViewModel();
            try { model.Tours = await _toursApi.GetActiveAsync(culture); } catch (Exception ex) { await _appLogger.LogErrorAsync("Tours", "LoadTours", "Error loading tours", ex); }

            return View(model);
        }

        [HttpGet("tour/{*slug}")]
        [HttpGet("en/tours/{*slug}")]
        [HttpGet("Home/TourDetail")]
        public async Task<IActionResult> TourDetail(string slug)
        {
            var culture = CurrentCulture;
            var path = Request.Path.Value ?? "";

            // Sanitize malformed or encoded tour slugs (e.g. %2Ftour%2Fmatera... or tour/matera... or tour aliano/carlo levi)
            if (!string.IsNullOrEmpty(slug))
            {
                var decodedSlug = System.Net.WebUtility.UrlDecode(slug);
                var cleanSlug = decodedSlug
                    .Replace("/tour/", "")
                    .Replace("tour/", "")
                    .Replace("%2f", "", StringComparison.OrdinalIgnoreCase)
                    .Trim('/', ' ');

                if (cleanSlug.Contains(" "))
                {
                    cleanSlug = cleanSlug.Replace(" ", "-");
                }

                if (cleanSlug != slug)
                {
                    var cleanTarget = culture == "en" ? $"/en/tours/{cleanSlug}" : $"/tour/{cleanSlug}";
                    return RedirectPermanent(cleanTarget);
                }
            }

            if (path.StartsWith("/Home/TourDetail", StringComparison.OrdinalIgnoreCase))
            {
                var target = culture == "en" ? $"/en/tours/{slug}" : $"/tour/{slug}";
                return RedirectPermanent(target);
            }

            Tour? tour = null;
            try
            {
                tour = await _toursApi.GetDetailBySlugAsync(slug, culture);
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("Tours", "LoadTourDetail", $"Error loading tour {slug}", ex);
            }

            if (tour == null) return NotFound();

            try
            {
                var gallery = await _toursApi.GetTourGalleryAsync(tour.Id);
                if (gallery != null && gallery.Any())
                {
                    tour.TourGalleryImages ??= new List<TourGalleryImage>();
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

            var model = new TourDetailViewModel { Tour = tour };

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

        [HttpGet("ncc-matera")]
        [HttpGet("en/ncc-matera")]
        [HttpGet("Home/NccMatera")]
        public async Task<IActionResult> NccMatera()
        {
            var culture = CurrentCulture;
            var path = Request.Path.Value ?? "";

            if (path.StartsWith("/Home/NccMatera", StringComparison.OrdinalIgnoreCase))
            {
                var target = culture == "en" ? "/en/ncc-matera" : "/ncc-matera";
                return RedirectPermanent(target);
            }

            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("ncc-matera", culture); } catch { }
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

        [HttpGet("ncc-bari")]
        [HttpGet("en/ncc-bari")]
        public async Task<IActionResult> NccBari()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("ncc-bari", culture); } catch { }
            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("SEO", "LoadServicesForBari", "Error loading bookable services", ex);
            }
            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch { }

            return View(model);
        }

        [HttpGet("ncc-basilicata")]
        [HttpGet("en/ncc-basilicata")]
        public async Task<IActionResult> NccBasilicata()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("ncc-basilicata", culture); } catch { }
            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("SEO", "LoadServicesForBasilicata", "Error loading bookable services", ex);
            }
            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch { }

            return View(model);
        }

        [HttpGet("ncc-puglia")]
        [HttpGet("en/ncc-puglia")]
        public async Task<IActionResult> NccPuglia()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("ncc-puglia", culture); } catch { }
            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("SEO", "LoadServicesForPuglia", "Error loading bookable services", ex);
            }
            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch { }

            return View(model);
        }

        [HttpGet("transfer-aeroporto-bari-matera")]
        [HttpGet("en/transfer-bari-airport-matera")]
        public async Task<IActionResult> TransferBariMatera()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("transfer-aeroporto-bari-matera", culture); } catch { }
            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("SEO", "LoadServicesForTransfer", "Error loading bookable services", ex);
            }
            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch { }

            return View(model);
        }

        [HttpGet("servizi")]
        [HttpGet("en/services")]
        public async Task<IActionResult> Services()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("services", culture); } catch { }
            try { model.FeaturedServices = await _servicesApi.GetFeaturedAsync(culture); } catch { }
            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch { }

            return View(model);
        }

        [HttpGet("contatti")]
        [HttpGet("en/contact")]
        public async Task<IActionResult> Contact()
        {
            var culture = CurrentCulture;
            var model = new HomeViewModel();

            try { model.Page = await _sitePagesApi.GetFullBySlugAsync("contact", culture); } catch { }
            try
            {
                var activeServices = await _servicesApi.GetActiveAsync(culture);
                model.Services = activeServices.Where(s => s.IsBookable).ToList();
            }
            catch { }
            try { model.Company = await _companyApi.GetCompanyProfileAsync(culture); } catch { }

            return View(model);
        }

        [HttpGet("note-legali")]
        [HttpGet("en/legal")]
        public IActionResult Legal()
        {
            return View();
        }

        [HttpGet("robots.txt")]
        public IActionResult Robots()
        {
            var sitemapUrl = "https://www.liancc.it/sitemap.xml";
            var sb = new StringBuilder();
            sb.AppendLine("User-agent: *");
            sb.AppendLine("Allow: /");
            sb.AppendLine("Disallow: /Contact/SendMessage");
            sb.AppendLine("Disallow: /Bookings/Create");
            sb.AppendLine();
            sb.AppendLine($"Sitemap: {sitemapUrl}");

            return Content(sb.ToString(), "text/plain", Encoding.UTF8);
        }

        [HttpGet("sitemap.xml")]
        public async Task<IActionResult> Sitemap()
        {
            var baseUrl = "https://www.liancc.it";
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            XNamespace xhtml = "http://www.w3.org/1999/xhtml";

            var urlset = new XElement(ns + "urlset",
                new XAttribute(XNamespace.Xmlns + "xhtml", xhtml.NamespaceName)
            );

            // 1. Home Page
            var homeAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/" },
                { "en", $"{baseUrl}/en" },
                { "x-default", $"{baseUrl}/" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/", "daily", "1.0", homeAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en", "daily", "1.0", homeAlternates));

            // 2. Fleet Page
            var fleetAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/flotta" },
                { "en", $"{baseUrl}/en/fleet" },
                { "x-default", $"{baseUrl}/flotta" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/flotta", "weekly", "0.8", fleetAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/fleet", "weekly", "0.8", fleetAlternates));

            // 3. Tours Page
            var toursAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/tour" },
                { "en", $"{baseUrl}/en/tours" },
                { "x-default", $"{baseUrl}/tour" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/tour", "weekly", "0.8", toursAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/tours", "weekly", "0.8", toursAlternates));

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
                            { "it", $"{baseUrl}/tour/{tour.Slug}" },
                            { "en", $"{baseUrl}/en/tours/{tour.Slug}" },
                            { "x-default", $"{baseUrl}/tour/{tour.Slug}" }
                        };

                        urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/tour/{tour.Slug}", "weekly", "0.7", tourAlternates));
                        urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/tours/{tour.Slug}", "weekly", "0.7", tourAlternates));
                    }
                }
            }
            catch (Exception ex)
            {
                await _appLogger.LogErrorAsync("SEO", "SitemapGeneration", "Error retrieving active tours for sitemap", ex);
            }

            // 5. Legal Page
            var legalAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/note-legali" },
                { "en", $"{baseUrl}/en/legal" },
                { "x-default", $"{baseUrl}/note-legali" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/note-legali", "monthly", "0.3", legalAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/legal", "monthly", "0.3", legalAlternates));

            // 6. NCC Matera
            var nccMateraAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/ncc-matera" },
                { "en", $"{baseUrl}/en/ncc-matera" },
                { "x-default", $"{baseUrl}/ncc-matera" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/ncc-matera", "weekly", "0.9", nccMateraAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/ncc-matera", "weekly", "0.9", nccMateraAlternates));

            // 7. NCC Bari
            var nccBariAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/ncc-bari" },
                { "en", $"{baseUrl}/en/ncc-bari" },
                { "x-default", $"{baseUrl}/ncc-bari" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/ncc-bari", "weekly", "0.9", nccBariAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/ncc-bari", "weekly", "0.9", nccBariAlternates));

            // 8. NCC Basilicata
            var nccBasilicataAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/ncc-basilicata" },
                { "en", $"{baseUrl}/en/ncc-basilicata" },
                { "x-default", $"{baseUrl}/ncc-basilicata" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/ncc-basilicata", "weekly", "0.9", nccBasilicataAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/ncc-basilicata", "weekly", "0.9", nccBasilicataAlternates));

            // 9. NCC Puglia
            var nccPugliaAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/ncc-puglia" },
                { "en", $"{baseUrl}/en/ncc-puglia" },
                { "x-default", $"{baseUrl}/ncc-puglia" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/ncc-puglia", "weekly", "0.9", nccPugliaAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/ncc-puglia", "weekly", "0.9", nccPugliaAlternates));

            // 10. Transfer Bari-Matera
            var transferAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/transfer-aeroporto-bari-matera" },
                { "en", $"{baseUrl}/en/transfer-bari-airport-matera" },
                { "x-default", $"{baseUrl}/transfer-aeroporto-bari-matera" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/transfer-aeroporto-bari-matera", "weekly", "0.95", transferAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/transfer-bari-airport-matera", "weekly", "0.95", transferAlternates));

            // 11. Services
            var servicesAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/servizi" },
                { "en", $"{baseUrl}/en/services" },
                { "x-default", $"{baseUrl}/servizi" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/servizi", "weekly", "0.8", servicesAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/services", "weekly", "0.8", servicesAlternates));

            // 12. Contact
            var contactAlternates = new Dictionary<string, string>
            {
                { "it", $"{baseUrl}/contatti" },
                { "en", $"{baseUrl}/en/contact" },
                { "x-default", $"{baseUrl}/contatti" }
            };
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/contatti", "weekly", "0.85", contactAlternates));
            urlset.Add(CreateUrlElement(ns, xhtml, $"{baseUrl}/en/contact", "weekly", "0.85", contactAlternates));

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

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}