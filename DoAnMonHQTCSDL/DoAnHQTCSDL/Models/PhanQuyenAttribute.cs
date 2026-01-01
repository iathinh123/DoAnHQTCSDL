using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
namespace DoAnLTW.Models
{
    public class PhanQuyenAttribute : ActionFilterAttribute
    {
        public string QuyenChoPhep { get; set; } // Ví dụ: "Quản lý,Thủ kho"

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // 1. Kiểm tra đã đăng nhập chưa
            var sessionNV = HttpContext.Current.Session["AdminUser"];
            if (sessionNV == null)
            {
                // Chưa đăng nhập -> Đá về trang login
                filterContext.Result = new RedirectToRouteResult(
                    new System.Web.Routing.RouteValueDictionary(new { controller = "Admin", action = "DangNhap" })
                );
                return;
            }

            // 2. Nếu có yêu cầu quyền cụ thể, kiểm tra chức vụ
            if (!string.IsNullOrEmpty(QuyenChoPhep))
            {
                string chucVuHienTai = HttpContext.Current.Session["ChucVu"] as string;

                // Nếu chức vụ hiện tại KHÔNG nằm trong danh sách cho phép
                // Ví dụ: QuyenChoPhep="Quản lý", mà chucVuHienTai="Nhân viên" -> Chặn
                if (!QuyenChoPhep.Contains(chucVuHienTai))
                {
                    // Không đủ quyền -> Chuyển hướng về trang báo lỗi hoặc trang chủ
                    filterContext.Result = new ContentResult
                    {
                        Content = "<h1>Bạn không có quyền truy cập chức năng này!</h1>"
                    };
                }
            }

            base.OnActionExecuting(filterContext);
        }
    }
}