using App.Application.Interfaces.Services.Masters;
using App.Application.Interfaces.Services.Settings;
using App.Domain.Models;
using App.Domain.Models.Dto.Masters;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace App.UI.Web.Controllers
{
    [Route("Tax")]
    public class TaxController : BaseController
    {
        private readonly ITaxService _taxService;
        private readonly IPtkpService _ptkpService;
        private readonly ILogger<TaxController> _logger;

        public TaxController(
            ITaxService taxService,
            IPtkpService ptkpService,
            ILogger<TaxController> logger)
        {
            _taxService = taxService;
            _ptkpService = ptkpService;
            _logger = logger;
        }

        [HttpGet("/Tax")]
        [HttpGet("/Tax/Index")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Index()
        {
            var model = new PageModel<Pph21BracketDto> { Title = "Konfigurasi Pajak (PPh 21)" };
            return View(model);
        }

        #region PPh21 Bracket
        [HttpPost("GetListPph21")]
        public async Task<IActionResult> GetListPph21([FromBody] DataTableRequest model)
        {
            try
            {
                var result = await _taxService.GetPph21PagedAsync(model);
                return Json(new
                {
                    draw = model.Draw,
                    recordsTotal = result.TotalCount,
                    recordsFiltered = result.TotalFilteredCount,
                    data = result.Items
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting PPh21 Bracket list");
                return StatusCode(500, new { draw = model.Draw, recordsTotal = 0, recordsFiltered = 0, data = Array.Empty<object>() });
            }
        }

        [HttpGet("GetDataPph21")]
        public async Task<IActionResult> GetDataPph21(int id)
        {
            try
            {
                var result = await _taxService.GetPph21ByIdAsync(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting PPh21 Bracket ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("SavePph21Async")]
        public async Task<IActionResult> SavePph21Async(PageModel<Pph21BracketDto> model)
        {
            try
            {
                if (model?.Item == null)
                    return Json(ActionResponse.Fail("Request data is missing or invalid."));

                if (model.Item.MaxAmount.HasValue && model.Item.MaxAmount.Value < model.Item.MinAmount)
                    return Json(ActionResponse.Fail("Max Amount cannot be less than Min Amount."));

                var result = await _taxService.SavePph21Async(model.Item);
                return result != null
                    ? Json(ActionResponse.Ok("Konfigurasi PPh21 Bracket berhasil disimpan."))
                    : Json(ActionResponse.Fail("Gagal menyimpan konfigurasi PPh21 Bracket."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving PPh21 Bracket");
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpDelete("DeletePph21")]
        public async Task<IActionResult> DeletePph21(int id)
        {
            try
            {
                var result = await _taxService.DeletePph21Async(id);
                return result > 0
                    ? Ok(ActionResponse.Ok("Konfigurasi PPh21 Bracket berhasil dihapus."))
                    : Ok(ActionResponse.Fail("Gagal menghapus konfigurasi PPh21 Bracket."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting PPh21 Bracket ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }
        #endregion

        #region Biaya Jabatan
        [HttpPost("GetListBiayaJabatan")]
        public async Task<IActionResult> GetListBiayaJabatan([FromBody] DataTableRequest model)
        {
            try
            {
                var result = await _taxService.GetBiayaJabatanPagedAsync(model);
                return Json(new
                {
                    draw = model.Draw,
                    recordsTotal = result.TotalCount,
                    recordsFiltered = result.TotalFilteredCount,
                    data = result.Items
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Biaya Jabatan list");
                return StatusCode(500, new { draw = model.Draw, recordsTotal = 0, recordsFiltered = 0, data = Array.Empty<object>() });
            }
        }

        [HttpGet("GetDataBiayaJabatan")]
        public async Task<IActionResult> GetDataBiayaJabatan(int id)
        {
            try
            {
                var result = await _taxService.GetBiayaJabatanByIdAsync(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Biaya Jabatan ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("SaveBiayaJabatanAsync")]
        public async Task<IActionResult> SaveBiayaJabatanAsync(PageModel<BiayaJabatanDto> model)
        {
            try
            {
                if (model?.Item == null)
                    return Json(ActionResponse.Fail("Request data is missing or invalid."));

                var result = await _taxService.SaveBiayaJabatanAsync(model.Item);
                return result != null
                    ? Json(ActionResponse.Ok("Konfigurasi Biaya Jabatan berhasil disimpan."))
                    : Json(ActionResponse.Fail("Gagal menyimpan konfigurasi Biaya Jabatan."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Biaya Jabatan");
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpDelete("DeleteBiayaJabatan")]
        public async Task<IActionResult> DeleteBiayaJabatan(int id)
        {
            try
            {
                var result = await _taxService.DeleteBiayaJabatanAsync(id);
                return result > 0
                    ? Ok(ActionResponse.Ok("Konfigurasi Biaya Jabatan berhasil dihapus."))
                    : Ok(ActionResponse.Fail("Gagal menghapus konfigurasi Biaya Jabatan."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting Biaya Jabatan ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }
        #endregion

        #region PTKP
        [HttpPost("GetListPtkp")]
        public async Task<IActionResult> GetListPtkp([FromBody] DataTableRequest model)
        {
            try
            {
                var result = await _ptkpService.GetPagedAsync(model);
                return Json(new
                {
                    draw = model.Draw,
                    recordsTotal = result.TotalCount,
                    recordsFiltered = result.TotalFilteredCount,
                    data = result.Items
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting PTKP list");
                return StatusCode(500, new { draw = model.Draw, recordsTotal = 0, recordsFiltered = 0, data = Array.Empty<object>() });
            }
        }

        [HttpGet("GetDataPtkp")]
        public async Task<IActionResult> GetDataPtkp(string code)
        {
            try
            {
                var result = await _ptkpService.GetByIdAsync(code);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting PTKP code {Code}", code);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("SavePtkpAsync")]
        public async Task<IActionResult> SavePtkpAsync(PageModel<PtkpDto> model)
        {
            try
            {
                if (model?.Item == null || string.IsNullOrWhiteSpace(model.Item.Ptkpcode))
                    return Json(ActionResponse.Fail("PTKP Code is required."));

                var result = await _ptkpService.SaveAsync(model.Item);
                return result != null
                    ? Json(ActionResponse.Ok("Konfigurasi PTKP berhasil disimpan."))
                    : Json(ActionResponse.Fail("Gagal menyimpan konfigurasi PTKP."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving PTKP");
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpDelete("DeletePtkp")]
        public async Task<IActionResult> DeletePtkp(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("PTKP code is required.");

            try
            {
                var result = await _ptkpService.DeleteAsync(code);
                return result > 0
                    ? Ok(ActionResponse.Ok("Konfigurasi PTKP berhasil dihapus."))
                    : Ok(ActionResponse.Fail("Gagal menghapus konfigurasi PTKP."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting PTKP code {Code}", code);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }
        #endregion
    }
}

