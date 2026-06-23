using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace licos_fe.Filters
{
    public class GlobalExceptionFilter : IExceptionFilter
    {
        private readonly ITempDataDictionaryFactory _tempDataDictionaryFactory;

        public GlobalExceptionFilter(ITempDataDictionaryFactory tempDataDictionaryFactory)
        {
            _tempDataDictionaryFactory = tempDataDictionaryFactory;
        }

        public void OnException(ExceptionContext context)
        {
            var tempData = _tempDataDictionaryFactory.GetTempData(context.HttpContext);
            
            // Đọc message từ inner exception nếu có (thường xảy ra khi dùng call async api client)
            var message = context.Exception.InnerException?.Message ?? context.Exception.Message;

            // Bỏ vào TempData global error key
            tempData["GlobalError"] = message;

            // Đánh dấu là đã xử lý xong không tung ra crash
            context.ExceptionHandled = true;

            // Điều hướng lại trang hiện tại để render lại layout với Bootstrap Toast,
            // bảo tồn UI và tránh 500 white screen.
            var currentPage = context.ActionDescriptor.RouteValues.ContainsKey("page") 
                ? context.ActionDescriptor.RouteValues["page"] 
                : "/Index";
                
            context.Result = new RedirectToPageResult(currentPage);
        }
    }
}
