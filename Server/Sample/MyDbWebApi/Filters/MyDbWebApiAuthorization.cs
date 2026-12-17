using DataBooster.DbWebApi;

namespace MyDbWebApi
{
	public class MyDbWebApiAuthorization : IDbWebApiAuthorization
	{
		public bool IsAuthorized(string userName, string storedProcedure, object state = null)
		{
			// TO DO, implement your own authorization logic
			return true;	// Allow
		}
	}
}
