using System.Net.Http.Headers;

namespace Common.ClientService
{
    public static class Extension
    {
        // Extension method to get the AuthenticationHeaderValue from HttpContext
        public static AuthenticationHeaderValue? GetAuthenticationHeaderValue(this HttpContext context)
        {
            // Check if the user is authenticated
            if (context.User.Identity?.IsAuthenticated == true)
            {
                // Retrieve the Authorization header from the request
                var authorizationHeader = context.Request.Headers["Authorization"].ToString();

                // Check if the Authorization header is not empty
                if (!string.IsNullOrEmpty(authorizationHeader))
                {
                    // Split the Authorization header into scheme and parameter
                    var array = authorizationHeader.Split(' ');

                    // If the split results in exactly two parts, return a new AuthenticationHeaderValue
                    if (array.Length == 2)
                    {
                        return new AuthenticationHeaderValue(array[0], array[1]);
                    }
                }
            }

            // Return null if the user is not authenticated or the Authorization header is invalid
            return null;
        }
    }
}
