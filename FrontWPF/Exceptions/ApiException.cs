using System;

namespace ClienteWpf.Exceptions;

public class ApiException : Exception
{
    public ApiException(string mensaje) : base(mensaje) { }
}