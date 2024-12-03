using System.Net.Http.Headers;

namespace DoctorClient.ApiServiceSetting
{
    public static class Extension
    {
        public static AuthenticationHeaderValue? GetAuthenticationHeaderValue(this HttpContext context)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var authorizationHeader = context.Request.Headers["Authorization"].ToString();

                if (!string.IsNullOrWhiteSpace(authorizationHeader) && authorizationHeader.Contains(' '))
                {
                    var array = authorizationHeader.Split(' ');

                    if (array.Length == 2)
                    {
                        return new AuthenticationHeaderValue(array[0], array[1]);
                    }
                }
            }
            return null;
        }
    }
}


