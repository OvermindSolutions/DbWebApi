using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using DataBooster.DbWebApi;

namespace MyDbWebApi
{
	/// <summary>
	/// Requires a signed-in user, then asks the registered <see cref="IDbWebApiAuthorization"/> whether that user may call the stored procedure.
	/// </summary>
	public class DbWebApiAuthorizeAttribute : TypeFilterAttribute
	{
		public DbWebApiAuthorizeAttribute() : base(typeof(DbWebApiAuthorizeFilter)) { }

		private sealed class DbWebApiAuthorizeFilter : IAuthorizationFilter
		{
			private readonly IDbWebApiAuthorization _Authorization;

			public DbWebApiAuthorizeFilter(IDbWebApiAuthorization authorization)
			{
				_Authorization = authorization;
			}

			public void OnAuthorization(AuthorizationFilterContext context)
			{
				var userIdentity = context.HttpContext.User?.Identity;

				if (userIdentity == null || !userIdentity.IsAuthenticated || string.IsNullOrEmpty(userIdentity.Name))
				{
					// Ask the client to sign in when an authentication scheme is configured; otherwise just refuse.
					var schemes = context.HttpContext.RequestServices.GetService<IAuthenticationSchemeProvider>();
					bool canChallenge = schemes?.GetDefaultChallengeSchemeAsync().GetAwaiter().GetResult() != null;
					context.Result = canChallenge ? new ChallengeResult() : new UnauthorizedResult();
					return;
				}

				string sp = context.RouteData.Values["sp"] as string;

				if (!_Authorization.IsAuthorized(userIdentity.Name, sp))
					context.Result = new ForbidResult();
			}
		}
	}
}
