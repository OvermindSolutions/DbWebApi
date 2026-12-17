using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DataBooster.DbWebApi;

namespace MyDbWebApi.Controllers
{
	[Route("api/[controller]/[action]")]
	public class MiscController : ControllerBase
	{
		[Authorize]
		[AcceptVerbs("GET", "POST")]
		public string WhoAmI()
		{
			string userName = User?.Identity?.Name;

			return string.IsNullOrEmpty(userName) ? "?" : userName;
		}

		[AcceptVerbs("GET", "POST")]
		public int DetectSpChanges(int elapsedMinutes)
		{
			return WebApiExtensions.DetectSpChanges(elapsedMinutes);
		}
	}
}
