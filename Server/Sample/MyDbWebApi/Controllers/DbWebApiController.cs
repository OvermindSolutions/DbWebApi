using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using DataBooster.DbWebApi;

namespace MyDbWebApi.Controllers
{
	[DbWebApiAuthorize]
	[DbWebApiHttpError]		// Error bodies in the ASP.NET Web API 2 shape that DbWebApi clients read.
	public class DbWebApiController : ControllerBase
	{
		private readonly MyDbWebApiSettings _Settings;

		public DbWebApiController(MyDbWebApiSettings settings)
		{
			_Settings = settings;
		}

		/// <summary>
		/// Auto-detect a request body. Invoking BulkExecute if sets of input parameters are wrapped in an array; or invoking Execute if input parameters are wrapped in a single dictionary.
		/// </summary>
		/// <param name="sp">Stored Procedure's fully qualified name</param>
		/// <param name="allParameters">Bound from the request body (JSON, XML, form or multipart)</param>
		/// <returns>The result data returned from the database, in the negotiated format</returns>
		[AcceptVerbs("GET", "POST", "PUT", "DELETE")]
		[Route("{sp}/{ext:regex(^(json|bson|xml|csv|xlsx|jsonp|razor)$)?}")]
		public IActionResult DynExecute(string sp, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InputParameters allParameters)
		{
			allParameters = InputParameters.SupplementFromQueryString(allParameters, Request);	// Supplement input parameters from URI query string.

			SetUserName(allParameters);							// Set the conventional User Name Parameter if configured.

			return this.DynExecuteDbApi(sp, allParameters);		// The main entry point to call the DbWebApi.
		}

		private void SetUserName(InputParameters dynParameters)
		{
			if (!string.IsNullOrEmpty(_Settings.UserNameReservedParameter) && User?.Identity != null)
			{
				string userName = User.Identity.Name;

				if (!string.IsNullOrEmpty(userName))
					dynParameters.SetParameter(_Settings.UserNameReservedParameter, userName);
			}
		}
	}
}
