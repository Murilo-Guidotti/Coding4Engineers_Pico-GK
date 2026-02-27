using Coding4Engineers.fixture;
using PicoGK;

try
{
    Library.Go(0.5f, FixtureMakerApp.Run);
}catch (Exception e)
{
    Console.WriteLine(e.ToString());
}


/*this is a repository for learning and testing PicoGK, a Geometry Kernel made by LEAP 71, the official website for the documentation is (picogk.org)
this repo is ONLY, for educational and learning purposes.
PicoGK is under the Apache 2.0 license, for commercial and non-commercial use.*/