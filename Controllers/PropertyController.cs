using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;
using System.Linq;

namespace Real_Estate.Controllers
{
    public class PropertyController : BaseController
    {
        private readonly ClsHouse _clsHouse;
        private readonly ClsProject _clsProject;
        private readonly ClsDropDown _clsDropDown;
        private readonly ClsPropertyMedia _clsPropertyMedia;

        public PropertyController(IConfiguration configuration) : base(configuration)
        {
            _clsHouse         = new ClsHouse(_connectionString);
            _clsProject       = new ClsProject(_connectionString);
            _clsDropDown      = new ClsDropDown(_connectionString);
            _clsPropertyMedia = new ClsPropertyMedia(_connectionString);
        }

        /// <summary>
        /// Properties listing page — scoped to the session company/project
        /// </summary>
        public IActionResult Index()
        {
            var houses     = _clsHouse.GetAllHouses(SessionCompanyId, SessionProjectId);
            var projects   = _clsProject.GetAllProjects(SessionCompanyId);
            var houseTypes = _clsDropDown.GetHouseTypes();
            var statuses   = _clsDropDown.GetHouseStatuses();

            var model = new HousePageViewModel
            {
                Houses        = houses,
                Projects      = projects,
                HouseTypes    = houseTypes,
                HouseStatuses = statuses,
                CompanyId     = SessionCompanyId ?? 0,
                ProjectId     = SessionProjectId
            };

            return View(model);
        }

        /// <summary>
        /// Layout / Media page for properties
        /// </summary>
        public IActionResult Layout()
        {
            var mediaItems = _clsPropertyMedia.GetAllPropertyMedia(SessionCompanyId, SessionProjectId);
            var mediaTypes = _clsPropertyMedia.GetAllMediaTypes();
            var properties = _clsHouse.GetAllHouses(SessionCompanyId, SessionProjectId);
            var houseTypes = _clsDropDown.GetHouseTypes();

            var model = new PropertyMediaPageViewModel
            {
                MediaItems = mediaItems,
                MediaTypes = mediaTypes,
                Properties = properties,
                HouseTypes = houseTypes,
                CompanyId  = SessionCompanyId ?? 0,
                ProjectId  = SessionProjectId
            };

            return View(model);
        }

        /// <summary>
        /// Get a single property by Id (for edit modal)
        /// </summary>
        [HttpGet]
        public IActionResult GetProperty(int id)
        {
            var house = _clsHouse.GetHouseById(id);
            if (house == null)
                return Json(new ResponseModel { Status = false, Message = "Property not found!" });

            return Json(new ResponseModel { Status = true, Data = house });
        }

        /// <summary>
        /// Add a new property
        /// </summary>
        [HttpPost]
        public IActionResult AddProperty(HouseModel model)
        {
            // Inject session scope
            model.CompanyId = SessionCompanyId ?? model.CompanyId;
            model.ProjectId = SessionProjectId ?? model.ProjectId;

            var result = _clsHouse.AddHouse(model);
            return Json(result);
        }

        /// <summary>
        /// Update an existing property
        /// </summary>
        [HttpPost]
        public IActionResult UpdateProperty(HouseModel model)
        {
            model.CompanyId = SessionCompanyId ?? model.CompanyId;

            var result = _clsHouse.UpdateHouse(model);
            return Json(result);
        }

        /// <summary>
        /// Delete a property
        /// </summary>
        [HttpPost]
        public IActionResult DeleteProperty(int id)
        {
            var result = _clsHouse.DeleteHouse(id);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  PROPERTY MEDIA (LAYOUT) — AJAX endpoints
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult GetPropertyMedia(int id)
        {
            var media = _clsPropertyMedia.GetPropertyMediaById(id);
            if (media == null)
                return Json(new ResponseModel { Status = false, Message = "Media not found!" });

            return Json(new ResponseModel { Status = true, Data = media });
        }

        [HttpPost]
        public IActionResult AddPropertyMedia(PropertyMediaModel model, List<IFormFile>? UploadFiles)
        {
            try
            {
                model.CompanyId = SessionCompanyId ?? model.CompanyId;
                model.ProjectId = SessionProjectId ?? model.ProjectId;

                if (UploadFiles != null && UploadFiles.Count > 0)
                {
                    var propertyId = model.PropertyId;
                    var mediaTypes = _clsPropertyMedia.GetAllMediaTypes();
                    var mediaType = mediaTypes.FirstOrDefault(m => m.Id == model.MediaTypeId);
                    var mediaTypeName = mediaType?.MediaTypeName?.ToLower() ?? "gallery";
                    mediaTypeName = mediaTypeName.Replace(" ", "").ToLower();

                    var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "property", propertyId.ToString(), mediaTypeName);
                    if (!Directory.Exists(uploadsDir))
                        Directory.CreateDirectory(uploadsDir);

                    bool isFirst = true;
                    foreach (var file in UploadFiles)
                    {
                        if (file.Length > 0)
                        {
                            var ext = Path.GetExtension(file.FileName);
                            var fileName = $"{Guid.NewGuid()}{ext}";
                            var filePath = Path.Combine(uploadsDir, fileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                                file.CopyTo(stream);

                            var dbFilePath = $"/uploads/property/{propertyId}/{mediaTypeName}/{fileName}";

                            var newMedia = new PropertyMediaModel
                            {
                                CompanyId = model.CompanyId,
                                ProjectId = model.ProjectId,
                                PropertyId = model.PropertyId,
                                MediaTypeId = model.MediaTypeId,
                                Title = isFirst ? (model.Title ?? file.FileName) : file.FileName,
                                Description = isFirst ? model.Description : null,
                                FilePath = dbFilePath,
                                ThumbnailPath = dbFilePath,
                                SortOrder = model.SortOrder,
                                IsFeatured = isFirst ? model.IsFeatured : false,
                                IsActive = true
                            };

                            _clsPropertyMedia.AddPropertyMedia(newMedia);
                            isFirst = false;
                        }
                    }

                    return Json(new ResponseModel { Status = true, Message = "Media uploaded successfully!" });
                }
                else
                {
                    var result = _clsPropertyMedia.AddPropertyMedia(model);
                    return Json(result);
                }
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult UpdatePropertyMedia(PropertyMediaModel model, List<IFormFile>? UploadFiles)
        {
            try
            {
                model.CompanyId = SessionCompanyId ?? model.CompanyId;
                model.ProjectId = SessionProjectId ?? model.ProjectId;

                if (UploadFiles != null && UploadFiles.Count > 0)
                {
                    var file = UploadFiles.FirstOrDefault();
                    if (file != null && file.Length > 0)
                    {
                        var propertyId = model.PropertyId;
                        var mediaTypes = _clsPropertyMedia.GetAllMediaTypes();
                        var mediaType = mediaTypes.FirstOrDefault(m => m.Id == model.MediaTypeId);
                        var mediaTypeName = mediaType?.MediaTypeName?.ToLower() ?? "gallery";
                        mediaTypeName = mediaTypeName.Replace(" ", "").ToLower();

                        var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "property", propertyId.ToString(), mediaTypeName);
                        if (!Directory.Exists(uploadsDir))
                            Directory.CreateDirectory(uploadsDir);

                        var ext = Path.GetExtension(file.FileName);
                        var fileName = $"{Guid.NewGuid()}{ext}";
                        var filePath = Path.Combine(uploadsDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                            file.CopyTo(stream);

                        model.FilePath = $"/uploads/property/{propertyId}/{mediaTypeName}/{fileName}";
                        model.ThumbnailPath = model.FilePath;
                    }
                }
                else if (model.Id > 0)
                {
                    var existing = _clsPropertyMedia.GetPropertyMediaById(model.Id);
                    if (existing != null)
                    {
                        model.FilePath = existing.FilePath;
                        model.ThumbnailPath = existing.ThumbnailPath;
                    }
                }

                var result = _clsPropertyMedia.UpdatePropertyMedia(model);
                return Json(result);
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult DeletePropertyMedia(int id)
        {
            var result = _clsPropertyMedia.DeletePropertyMedia(id);
            return Json(result);
        }
    }
}
