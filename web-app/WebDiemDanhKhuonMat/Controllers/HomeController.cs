using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var vm = new TrangChuViewModel();

            // Chỉ Admin mới xem số liệu tổng (giảng viên chỉ thấy nút vào lớp của mình)
            if (User.IsInRole(VaiTro.Admin))
            {
                vm.SoLop = _context.LopHocPhan_DS(null, null, null).Count;

                var dsSinhVien = _context.SinhVien_DS(null, null);
                vm.SoSinhVien = dsSinhVien.Count;
                foreach (var sv in dsSinhVien)
                {
                    if (sv.DongYSinhTrac)
                    {
                        vm.SoDongY++;
                        if (_context.Embedding_DS(sv.MaSV).Count > 0)
                        {
                            vm.SoDaDangKyKhuonMat++;
                        }
                    }
                }

                var dsGiangVien = _context.GiangVien_DS(null);
                vm.SoGiangVien = dsGiangVien.Count;
                vm.SoChuaCoTaiKhoan = dsGiangVien.Count(g => string.IsNullOrEmpty(g.UserId));
            }
            return View(vm);
        }


        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
