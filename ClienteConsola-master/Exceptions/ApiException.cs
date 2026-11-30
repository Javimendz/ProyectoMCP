using System;

namespace ClienteConsola.Exceptions;

public class ApiException : Exception
{
    public ApiException(string mensaje) : base(mensaje) { }
}