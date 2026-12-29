using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning.Story;
using NUnit.Framework;

namespace FeelTheMath.Tests.EditMode
{
    /// <summary>
    /// Verbal exams on paper: everyday answers, the way somebody who understood the topic would say them, without commas
    /// and full stops, just as speech recognition writes them. Every idea has to come across, some of them only when the
    /// class asks. The answers were made up for this test; they are no recordings of learners.
    /// </summary>
    public class StoryAnswerTests
    {
        // The topic and the question (its number, or a word of the topic) | the answer | idea: what is said when the class asks for it
        private const string Said = @"
precalc.u1.0 | the slope tells you how steep it is so you take the two points and see how much it goes up and divide that by how much it goes to the right if it's negative the line goes down
precalc.u1.0 | okay so the slope says how steep the line is and you take the two y values subtract them and divide by the difference of the x values | 3: then it goes down
precalc.u1.1 | you pick another point nearby and draw a line through the two of them then you slide the second one closer and closer until the line is the tangent and the slope you get there is the answer because it gets closer to one value
precalc.u1.2 | it's a straight line that begins at ten because that is what you pay even when you don't use any data and for each gigabyte it climbs by two so two is the slope
precalc.u1.2 | it's a straight line that starts at ten because you pay that even if you use nothing and it goes up two dollars for every gigabyte
precalc.u1.3 | when it's steep the car is fast and when it's flat it is not moving you can also take the total distance divided by the total time for the average speed
precalc.u1.slope | that's how much y goes up when x goes up by one | 1: for one step to the right
precalc.u1.tangent-line | it's a line that just touches the curve in one spot and has the same steepness there
precalc.u2.0 | you put a number in and get a number out and for each number you put in there's only one answer on a graph you go to the x value and look how high it is and a vertical line should hit it just once
precalc.u2.1 | if you add something at the end the whole graph goes up if you change the x inside the brackets it moves left or right but the other way around than you think because x has to be bigger to get the same result
precalc.u2.1 | if you add something at the end the graph moves up and if you put it inside with the x it moves left or right but it's the opposite of what you'd think so x minus three goes to the right | 3: because x has to be three bigger to get the same result
precalc.u2.2 | taking off twenty percent is a function and taking off five dollars is another function you put the output of the first into the second and it's a composition and the order matters because you get different prices
precalc.u2.3 | you rearrange it so that celsius is alone that's called the inverse function and it undoes the first one so you end up where you started
precalc.u2.3 | you take the formula and solve it for celsius so you undo everything in reverse order first subtract thirty two and then divide by one point eight that's the inverse function
precalc.u2.domain | those are all the x values you're allowed to plug in
precalc.u2.shift | you move the whole graph over without changing its shape
precalc.u3.0 | because when you factor you get two things multiplied together and if the product is zero one of them must be zero so you move everything to one side and then set each bracket equal to zero and get the solutions
precalc.u3.0 | because if a product is zero then one of the factors has to be zero so you get two easy equations | 2: you bring everything to one side so there's a zero on the other side | 3: one solution
precalc.u3.1 | it's the slope of the line between two points that are h apart if you put zero right away you divide by zero so you simplify until the h on the bottom cancels and then you let h go to zero and have the slope of the tangent
precalc.u3.2 | when it lands the height is zero so i set the formula equal to zero and use the quadratic formula and the highest point is in the middle between the two times
precalc.u3.2 | it lands when the height is zero so you solve the quadratic equation and the highest point is the vertex which is right in the middle of the zeros
precalc.u3.3 | the first one does one third of the tank per hour and the second does one sixth together that's a half so it takes two hours
precalc.u3.difference-of-squares | a squared minus b squared is a plus b times a minus b
precalc.u3.vertex | the highest or lowest point of a parabola | 1: exactly in the middle between them
precalc.u4.0 | you just look at the biggest exponent because for huge numbers the other parts don't matter if it's even both ends go in the same direction if it's odd they go in different directions and a negative sign flips everything
precalc.u4.1 | you can't divide by zero so the graph has no point there either there's a hole if you can cancel it or it goes up to infinity which is a vertical asymptote and you check numbers on the left and the right to see if it goes up or down
precalc.u4.1 | there can be a vertical asymptote where it shoots up to infinity or if the top is zero too it's just a hole | 0: it doesn't have one it's undefined | 3: you try a number really close to it and look at the sign
precalc.u4.2 | you take all the costs and divide by how many shirts you print the two hundred gets spread over more shirts so each one gets cheaper and it gets really close to five dollars but never below
precalc.u4.3 | volume is length times width times height and all of them depend on how big the cut is so you have x times x times x which is x cubed
precalc.u4.3 | if you cut x from every corner the box is x high and the length and the width both get shorter by two x and you multiply all three so you get x cubed
precalc.u4.multiplicity | how many times a root shows up like if it's squared it counts twice and then the graph just touches the axis
precalc.u4.vertical-asymptote | a vertical line that the graph gets closer and closer to but never reaches because you'd divide by zero
precalc.u5.0 | linear means you always add the same number like plus five every day and exponential means you multiply like doubling every day so it gets faster and faster and in the end the exponential is way bigger
precalc.u5.0 | linear means you add the same amount each time and exponential means you multiply by the same number each time so exponential gets way bigger in the end | 2: it gets faster and faster
precalc.u5.1 | a logarithm tells you the exponent like log of one hundred is two because ten to the second is a hundred it's the opposite of an exponential function so you can get the x down when it's in the exponent
precalc.u5.2 | the radioactive carbon breaks down over time half of it is gone after a certain time so you check how much is left and then you can count the half lives to know how old it is
precalc.u5.2 | the carbon decays and every fifty seven hundred years half of it is gone so you measure how much is left and use a logarithm to get the time
precalc.u5.3 | every year you have five percent more so you multiply by one point oh five and you also get interest on the interest and to find the time you use a logarithm
precalc.u5.doubling-time | the time it takes until there's twice as much and it's always the same
precalc.u5.natural-logarithm | it's the log with base e so it tells you e to what power gives you that number
precalc.u6.0 | you have a circle with radius one and you go around it by the angle then the x coordinate is the cosine and the y coordinate is the sine and when you keep going around it repeats like a wave
precalc.u6.1 | because a radian is when the arc is as long as the radius so a whole circle is two pi and the length of an arc is just radius times angle and the derivative of sine is just cosine with nothing extra
precalc.u6.1 | because then the derivative of sine is just cosine without an extra factor and a radian is the length of the arc on the unit circle | 0: when the arc is as long as the radius | 1: two pi | 2: radius times the angle
precalc.u6.2 | you walk some distance away and measure that then you measure the angle to the top and then you use tangent because tangent is opposite over adjacent
precalc.u6.3 | the amplitude is half the difference between high and low tide the period is about twelve hours and then you add the average water level
precalc.u6.3 | you need the average water level in the middle then the amplitude is half of the difference between high and low tide and the period is about twelve hours | 2: then you add a number at the end to shift it up
precalc.u6.amplitude | how high the wave goes from the middle to the top
precalc.u6.radian | it's an angle where the arc is as long as the radius and a full circle is two pi of them
stats.u1.0 | for the mean you add everything up and divide by the number of values for the median you put them in order and take the middle one if there's a really huge value the mean gets pulled up but the median doesn't so for things like salaries you should use the median
stats.u1.0 | the mean is the sum divided by how many there are and the median is the one in the middle when you sort them and if there are outliers you should use the median | 2: the mean changes a lot but the median hardly moves
stats.u1.1 | one of them could be really hot in summer and freezing in winter and the other one is always the same you measure how far the numbers are from the average with the standard deviation you square the differences and take the root
stats.u1.2 | the average goes up like crazy because of the billionaire but the median doesn't change so i would report the median because it's more typical
stats.u1.2 | the average goes way up to like a hundred million but nobody earns that so i'd use the median because it stays at fifty thousand
stats.u1.3 | maybe the history test was much harder so everybody else had like fifty points you compare with the class average and see how many standard deviations you are above it
stats.u1.interquartile-range | it's how wide the middle half of the data is so the third quartile minus the first
stats.u1.median | you line up all the numbers from smallest to biggest and it's the one in the middle
stats.u1.median | you sort all the numbers and take the middle one
stats.u1.standard-deviation | how much the numbers are spread out around the average
stats.u2.0 | it means there's a strong relationship and when one goes up the other one goes up too but it doesn't mean that one causes the other and it only works for straight lines
stats.u2.1 | you look at how far each dot is from the line you square those and add them all and the best line has the smallest total then you look at the residuals and they should look random
stats.u2.1 | you choose the line where the squared vertical distances are as small as possible and then you look at the residuals and they shouldn't have a pattern
stats.u2.2 | no because ice cream doesn't cause drowning it's just that when it's summer people buy more ice cream and also swim more you'd have to do an experiment to prove it
stats.u2.3 | if you study one more hour you get four more points and if you don't study at all you get fifty two but you can't use it for a hundred hours because that's way outside of the range
stats.u2.3 | if you study zero hours you get fifty two and each hour gives you four more points but you can't use it for like fifty hours because that's outside the data and it doesn't prove that studying causes it
stats.u2.least-squares-line | the line that makes the sum of the squared errors as small as it can be | 1: to make predictions
stats.u2.residual | it's how far off the prediction is so the real value minus what the line says
stats.u2.two-way-table | a table that counts people by two things at once like boys and girls and whether they like sports
stats.u3.0 | if you take a hundred days like this it rains on seventy of them so it could still be sunny and one day alone doesn't prove anything zero percent would be impossible and a hundred percent certain
stats.u3.0 | on days like this it rains seventy percent of the time so out of ten days like that about seven have rain and it can still stay dry | 2: no because there was still a thirty percent chance that it stays dry | 3: zero means it's impossible and one means it definitely happens
stats.u3.1 | only when they're independent so when the first one doesn't change the second like flipping a coin twice if you take cards and don't put them back the probability changes after the first card
stats.u3.2 | because almost nobody has the disease and the test makes some mistakes so there are a lot more healthy people with a false positive than really sick ones
stats.u3.2 | since the disease is so rare almost everybody who gets tested is healthy and even a small error rate gives a lot of false positives so there are more false alarms than sick people | 0: only a few
stats.u3.3 | you calculate the probability that you don't get any six that's five sixths to the power of four and then one minus that
stats.u3.complement | everything that isn't the event so one minus the probability
stats.u3.conditional-probability | the chance of something if you already know that something else happened | 1: only the ones where the other thing happened
stats.u3.probability | a number between zero and one that says how likely something is
stats.u4.0 | it's what you get on average if you do it many many times you multiply each value with its probability but in one try you could get something completely different like with a die the expected value is three point five and you can never roll that
stats.u4.1 | you can just add the averages and you can add the variances but not the standard deviations and it only works if the parts are independent
stats.u4.1 | you can just add the means but for the spread you have to add the variances and then take the square root so it's less than the sum | 3: they have to be independent
stats.u4.2 | they take the probability of an accident times what it costs and then they charge more than that and because they have thousands of customers it evens out
stats.u4.3 | you have a one in four chance for every question so on average you'd get two or three right and passing is really unlikely
stats.u4.3 | you'd get one in four right so two and a half on average and it's binomial and getting all ten right is almost impossible
stats.u4.binomial | you count how many times you win when you try something a fixed number of times
stats.u4.binomial | you do the same thing a certain number of times and count how often it works and the chance is always the same
stats.u4.distribution | it tells you which values can come out and how likely each one is | 1: one
stats.u5.0 | if you choose them randomly then they represent the whole country the margin of error gets smaller when you ask more people and it doesn't matter how big the country is just like tasting soup with one spoon
stats.u5.0 | if you pick them randomly they look like the whole country and the error depends on the size of the sample and not on how many people live there it's only around three percent | 2: it gets smaller
stats.u5.1 | it's a range around your estimate and if you repeat the poll a hundred times about ninety five of the ranges contain the true number it doesn't mean that ninety five percent of people are in there and for more confidence it gets wider
stats.u5.2 | only certain people go to that website so they don't represent everybody it's biased and even with millions of answers it doesn't get better
stats.u5.2 | because the people who visit that website and want to answer aren't like everybody else so it's biased and two million biased answers are still biased and a random sample would be better
stats.u5.3 | it could be anywhere between forty nine and fifty five so it's not sure that they won you would have to ask more people
stats.u5.bias | when your survey is always wrong in the same direction because you asked the wrong people
stats.u5.bias | when your survey is off in one direction because you asked the wrong people and asking more people doesn't fix it
stats.u5.central-limit-theorem | if you take averages of big samples they're always normally distributed even if the data itself isn't | 1: doesn't matter the averages are still normal
stats.u6.0 | you assume that the null hypothesis is true like the person is innocent then you collect data and calculate the probability of getting that by chance and if it's really small you reject it
stats.u6.1 | if there was only luck you would get a result like that three percent of the time it's less than five percent so you reject the null but it's not the probability that the null hypothesis is true and it doesn't say if the effect is big
stats.u6.1 | if the null hypothesis were true you'd only see something this extreme three percent of the time but it doesn't mean that there's a three percent chance that the null hypothesis is true | 1: yes it's less than five percent so you reject the null hypothesis | 3: no it doesn't
stats.u6.2 | you give them cups in random order without telling them which one it is if they guess they get half of them right so if they get nine out of ten it's probably not luck
stats.u6.3 | significant just means it's probably not luck if you test thousands of people even small effects are significant so you have to look at how big it is and if it's worth the side effects
stats.u6.3 | significant only means it's probably not just luck but the effect is tiny so you have to think about whether it's worth it with the side effects and the price | 1: because they tested a huge number of people
stats.u6.p-value | the probability that you get a result like that just by luck
stats.u6.power | how likely it is that you find the effect if there really is one
stats.u6.power | the chance that your test finds something if it's really there
stats.u6.test-statistic | it says how many standard errors you're away from what you'd expect
calc1.u1.0 | it's where the function is going when you get really close to the x value from the left and from the right it doesn't matter what the function does exactly at that point there could even be a hole and if the left and the right don't go to the same place the limit doesn't exist
calc1.u1.0 | it's what the function gets close to when x gets close to that point and it doesn't matter what happens exactly at the point it might even have a hole there | 3: if the left side and the right side go to different values
calc1.u1.1 | because you'd get zero divided by zero so you factor the numerator into x minus three times x plus three then the x minus three cancels and you plug in three and get six
calc1.u1.2 | the price suddenly jumps up from the left side it's three dollars and from the right side it's six dollars so the limit doesn't exist
calc1.u1.2 | it jumps from three to six at one hour the limit from the left is three and from the right it's six so the limit doesn't exist
calc1.u1.3 | the temperature can't jump it has to go through every value between ten and twenty so it must hit fifteen at some point
calc1.u1.continuous | you can draw it without taking your pencil off the paper so there are no gaps and the limit is the same as the function value
calc1.u1.one-sided-limit | you only come from the left or only from the right | 1: if both of them are the same there's a normal limit
calc1.u1.squeeze-theorem | if a function is stuck between two others and they both go to the same number then it has to go there too
calc1.u2.0 | the derivative is the slope of the tangent line you take two points and calculate the slope between them and then you bring them closer together until the distance is almost zero and the slope approaches the real value
calc1.u2.1 | you take the derivative of the first one and keep the second one the same then you do it the other way around and add both together because when both functions change each of the changes matters
calc1.u2.1 | you take the derivative of the first times the second plus the first times the derivative of the second because both of them are changing at the same time
calc1.u2.2 | it's the velocity so after three seconds it's going thirty meters per second and it's accelerating
calc1.u2.3 | it says that when they have made a hundred lamps the next one costs seven dollars so seven dollars per lamp but it's not the average price
calc1.u2.3 | when they're making a hundred lamps one more lamp costs about seven dollars more so if they can sell it for more than that they should make it | 1: dollars per lamp | 2: no only the next one
calc1.u2.differentiable | the graph is smooth so there are no corners or jumps and you can find the slope there
calc1.u2.power-rule | you put the exponent in front and then subtract one from the exponent
calc1.u2.the-number-e | it's about two point seven and e to the x is its own derivative
calc1.u3.0 | first you find the outer function and the inner function you take the derivative of the outer one and leave the inside alone and then you multiply by the derivative of the inside it's like gears where one turns the other
calc1.u3.0 | when you have a function inside of another one you take the derivative of the outside keep the inside and multiply by the derivative of the inside because the rates multiply like gears
calc1.u3.1 | you take the derivative of both sides so you get two x plus two y times y prime equals zero because twenty five is a constant and then you solve that for y prime and get negative x over y
calc1.u3.2 | temperature depends on height and height depends on time so you multiply six times two and get twelve degrees every hour
calc1.u3.2 | six degrees per kilometer times two kilometers per hour so it gets colder by twelve degrees per hour | 0: the temperature depends on the height and the height depends on the time
calc1.u3.3 | it goes the other way so you put in kilometers and get the hours and its slope is one divided by the original slope so at fifty kilometers an hour it's one fiftieth of an hour
calc1.u3.composite-function | one function inside another one so you do the inside first and then put the result in the outside one
calc1.u3.implicit-equation | an equation where y isn't alone on one side like x squared plus y squared equals twenty five
calc1.u4.0 | first you need a formula for the volume of the cone with the height then you take the derivative with respect to time so you get the rate of the volume and the rate of the height and at the end you plug in the numbers
calc1.u4.1 | when you have a fraction and both the top and the bottom go to zero then you can take the derivative of the top and the derivative of the bottom separately and then try the limit again it's not the quotient rule
calc1.u4.1 | if you get zero over zero you can take the derivative of the top and of the bottom separately and then take the limit again it's not the quotient rule
calc1.u4.2 | you take the derivative and set it equal to zero because at the highest point it stops for a moment and that's at two seconds
calc1.u4.3 | you use the tangent line at one hundred the slope there is one over twenty so three times that is point one five and you add it to ten
calc1.u4.3 | the slope of the root at a hundred is one over twenty and three steps of that is point one five so it's about ten point one five and that's a bit too much because the curve bends down
calc1.u4.linear-approximation | near a point you use the tangent line instead of the curve
calc1.u4.speed | how fast you go no matter in which direction so it's never negative
calc1.u5.0 | you find where the derivative is zero and also where it doesn't exist then you check the endpoints too and you compare all the values and take the biggest
calc1.u5.0 | you set the derivative to zero to find the critical points and also check the end points and then compare all the values and take the biggest one | 1: yes at a corner where there's no derivative
calc1.u5.1 | if the first derivative is positive the graph is going up and if it's zero you might have a maximum or minimum if the second derivative is positive it's curved like a smile and when it changes sign you have an inflection point
calc1.u5.2 | you write the area as x times twenty minus x then you take the derivative and set it to zero and you get ten so it's a square
calc1.u5.2 | two sides together are twenty so the area is x times twenty minus x you take the derivative and set it to zero and get ten so it's a square
calc1.u5.3 | the average speed was a hundred and twenty so at some point it had to go exactly that fast because of the mean value theorem
calc1.u5.concave-up | it's curved like a u and the slope is always increasing
calc1.u5.inflection-point | where the curve changes from bending up to bending down | 1: it's the steepest there
calc1.u5.local-maximum | it's higher than everything right next to it but there could be a higher one somewhere else | 1: no there can be higher ones
calc1.u6.0 | it's the area under the curve you cut it into lots of little rectangles and add up their areas width times height and the smaller the rectangles get the more exact it is
calc1.u6.1 | it says that integration and differentiation are opposites the area function changes at the rate of the height of the graph so you just find the antiderivative and plug in both ends and subtract and you don't have to add up all those rectangles
calc1.u6.1 | it says that derivatives and integrals are opposites so to get the area you just find an antiderivative and subtract the values at the ends you don't need all those rectangles | 1: as fast as the height of the function there
calc1.u6.2 | you integrate the flow rate that's the area under the graph and then you add what was in there at the start
calc1.u6.3 | it's how far you've driven sixty times two is one hundred twenty and eighty more so in total two hundred kilometers
calc1.u6.3 | the area is how far you drove so sixty times two plus eighty is two hundred kilometers
calc1.u6.antiderivative | it's the reverse of a derivative so if you take the derivative of it you get the original function
calc1.u6.constant-of-integration | it's the plus c because when you take the derivative a constant disappears
calc1.u6.substitution | you call the inside part u so the integral gets easier it's the chain rule backwards
calc1.u7.0 | it's an equation that has derivatives in it it tells you how something changes and you're looking for a function and you can plug it back into the equation to see if it works
calc1.u7.0 | it's an equation that has a function and its derivative in it and to solve it you separate the variables and integrate both sides and you need a starting value to get c | 1: how fast it's changing
calc1.u7.1 | you get all the y's on one side and the x's on the other side then you integrate both sides don't forget plus c and then you use e to get rid of the natural log
calc1.u7.2 | the hotter it is compared to the room the faster it cools down so the rate is k times the difference between the soup and the room and in the end it reaches room temperature
calc1.u7.2 | the soup gets colder in proportion to the difference between it and the room so at first it's fast and then slower and in the end it's as cold as the kitchen | 1: t prime is minus k times t minus the room temperature
calc1.u7.3 | the more bacteria there are the faster they grow so it's two to the power of t but in real life they run out of food
calc1.u7.exponential-growth | the more you have the faster it grows like bacteria | 1: it doubles
calc1.u7.initial-condition | it tells you where the function starts so you can find the constant c
calc1.u7.slope-field | you draw little lines everywhere that show the slope and then you can follow them to see the solutions
calc1.u8.0 | displacement is just how far you are from where you started and if you go back it subtracts you integrate the velocity to get it but for the total distance you use the absolute value of the velocity
calc1.u8.1 | you cut it into really thin slices calculate the area of each slice times the thickness and then integrate
calc1.u8.1 | you cut it into really thin slices and find the area of each slice multiply by the thickness and integrate that
calc1.u8.2 | you integrate the temperature and divide by twenty four and on the graph it's a horizontal line that has the same area as the curve
calc1.u8.3 | every slice is a circle with the area pi r squared and then you integrate along the axis
calc1.u8.3 | you slice it into thin disks the radius is the value of the function so the area is pi r squared and then you integrate that
calc1.u8.average-value | the integral divided by the length of the interval it's like if you make everything flat | 1: a rectangle with the same area
calc1.u8.volume-by-slicing | you add up the areas of all the slices with an integral | 0: cut it into slices
calc2.u1.0 | a definite integral gives you a number that's the area between two limits and an indefinite one gives you a function plus c because when you take the derivative constants go away
calc2.u1.0 | the definite one has limits and gives you a number like an area and the indefinite one gives you a function plus c | 3: because lots of functions have the same derivative
calc2.u1.1 | for the left sum you use the value at the left side of each rectangle and the trapezoid takes the average of the two sides if the function is increasing the left sum is too small and with more rectangles it gets more accurate
calc2.u1.2 | you subtract the rate that blows away from the rate that falls then integrate it and add how much was there at the start
calc2.u1.2 | you take the rate of snow coming in minus the rate that blows away and integrate it over the time and add what was there in the beginning
calc2.u1.3 | you multiply each speed by ten seconds and add everything together but it's only approximate because the speed changes
calc2.u1.integrand | that's the function that you're integrating the part between the integral sign and the d x | 1: how high it is
calc2.u1.trapezoid-rule | instead of rectangles you use trapezoids so you connect the points with straight lines and it's more accurate | 0: like a rectangle with a slanted top | 1: because it's more exact
calc2.u2.0 | it comes from the product rule you pick a u and a dv take the derivative of u and integrate dv and you pick u so that it gets simpler then you have u v minus another integral
calc2.u2.1 | you replace infinity with a letter like b and then take the limit as b goes to infinity if the area approaches a number it converges but the function has to go down quickly enough
calc2.u2.1 | because the function gets small so quickly that the area approaches a number you integrate up to b and then let b go to infinity like for one over x squared but one over x doesn't work
calc2.u2.2 | integration by parts for the first one because x becomes one when you take the derivative and for the second one you factor the bottom and use partial fractions
calc2.u2.3 | because gravity gets weaker the farther away you are so the integral converges and there's an escape velocity
calc2.u2.3 | gravity gets weaker really fast when you're further away so the integral converges to k over r and that's a finite number that's why there's an escape velocity
calc2.u2.improper-integral | when one of the limits is infinity so you have to take a limit
calc2.u2.partial-fractions | you break up a complicated fraction into simpler ones that you can integrate | 1: just one factor at the bottom
calc2.u2.trig-substitution | you replace x with a sine or tangent so the square root goes away
calc2.u3.0 | you start at a point and find the slope there then you take a small step along that slope and do it again from there it's not exact because the slope changes in between
calc2.u3.0 | you start at a point and take the slope and go a little step in that direction and then calculate the slope again it's not exact because the slope changes during the step but smaller steps are better
calc2.u3.1 | at the start they look the same but exponential growth keeps going forever and logistic growth levels off at the carrying capacity it's fastest halfway
calc2.u3.2 | in the beginning only a few people know so it spreads slowly and at the end almost everybody has already heard it so it slows down it's fastest when half of the school knows
calc2.u3.2 | first only a few people know it so it spreads slowly and at the end everybody knows it already so it's fastest when half of them know it that's four hundred
calc2.u3.3 | the rate is minus zero point two times the amount so it's exponential decay and after a long time there's almost nothing left
calc2.u3.Euler's-method | you take little steps and each time you use the slope where you are
calc2.u3.equilibrium | when the derivative is zero so nothing changes
calc2.u3.particular-solution | just one of the solutions the one that goes through your starting point | 1: you know what c is
calc2.u4.0 | the area of a disc is pi r squared if there's space between the region and the axis you get a hole and then you subtract the inner circle and then you integrate
calc2.u4.1 | you split the curve into tiny straight lines use the pythagorean theorem for each one so you get the square root of one plus the derivative squared and integrate that
calc2.u4.1 | you cut it into tiny straight pieces and use pythagoras to get the length of each one and then add them all up with an integral | 2: the square root of one plus f prime squared
calc2.u4.2 | first you need the equation of the curve then the derivative and you put that into the arc length formula and integrate
calc2.u4.3 | multiply the area of each slice by its thickness and add them all up if you make them infinitely thin it's an integral
calc2.u4.3 | the area of a slice times its thickness is the volume of the slice and you add up all of them and if the slices get thinner and thinner it becomes an integral
calc2.u4.cross-section | what you see when you cut through it like a slice of bread | 1: for the area so you can get the volume
calc2.u4.solid-of-revolution | you take a region and spin it around an axis | 1: a round three d shape like a vase
calc2.u5.0 | you can see where something is at a certain time and which direction it's going and it can make loops because x and y are separate functions
calc2.u5.0 | they show where you are at each time and which direction you go and the curve can go in a circle or cross itself which a function can't do | 3: a point with x and y
calc2.u5.1 | you say how far it is from the origin and at what angle if you go around once more you're at the same point and a negative radius goes in the opposite direction
calc2.u5.2 | it goes around in a circle with radius three and the speed is always the same
calc2.u5.2 | it's a circle with radius three because x squared plus y squared is nine and the speed is always three
calc2.u5.3 | you use polar coordinates and cut it into little pizza slices and then integrate one half r squared
calc2.u5.pole | it's the center where r is zero
calc2.u5.velocity-vector | it's an arrow that points in the direction the thing is moving and the length is the speed
calc2.u5.velocity-vector | the derivatives of x and y and it points in the direction you're moving | 1: how fast it is
calc2.u6.0 | you add more and more of them and see if the partial sums get closer to a number the terms have to get smaller and smaller like one half plus one fourth plus one eighth that's one
calc2.u6.1 | it's a polynomial that looks almost like the function around a point because all the derivatives match and the more terms you take the better it is so calculators can use it to get sine and cosine
calc2.u6.1 | it's a polynomial that has the same value and the same derivatives as the function at one point so near that point it's almost the same and you can calculate things like sine with it | 2: it gets more accurate and works further away
calc2.u6.2 | each bounce is half of the previous one so it's a geometric series with ratio one half and that converges
calc2.u6.3 | it uses the taylor series and only needs two or three terms because the error gets really small
calc2.u6.3 | it uses the taylor polynomial so x minus x cubed over six and because point one is so small a few terms are enough and the error is smaller than the next term
calc2.u6.Taylor-polynomial | a polynomial that copies a function near a point by using its derivatives | 1: the same value and the same slope
calc2.u6.geometric-series | you always multiply by the same number and it only converges if that number is smaller than one
calc2.u6.harmonic-series | one plus a half plus a third and so on and it goes to infinity even though the numbers get smaller
calc3.u1.0 | you multiply the x's and the y's and the z's and add them together so you get a number if it's zero they're at ninety degrees if it's positive they point in the same direction
calc3.u1.0 | it's a number that tells you how much they point in the same direction if it's zero they're perpendicular you multiply the components and add it all up
calc3.u1.1 | the plane goes through the point and the arrow is the normal so it's at a right angle to the plane any other point is in the plane if the dot product is zero and the numbers in front of x y and z are the normal vector
calc3.u1.2 | only the horizontal part helps you get it with the dot product so force times cosine of the angle if you pull straight up you do nothing
calc3.u1.2 | only the part that goes forward counts so you take the force times the cosine of the angle or the dot product the part that goes up doesn't do any work
calc3.u1.3 | the lines show places with the same elevation if they're close it's really steep and if they're far apart it's flat
calc3.u1.cross-product | you get a vector that's perpendicular to both of them and its length is the area of the parallelogram
calc3.u1.level-curve | all the points where the surface has the same height like on a map
calc3.u1.unit-vector | a vector that has length one you use it for directions
calc3.u2.0 | because velocity also has a direction and if you go around a curve the direction changes so there is acceleration and in a circle it points toward the center
calc3.u2.1 | it's how much a curve bends you look at how fast the tangent direction changes when you go along for a circle it's one divided by the radius so small circles have more curvature
calc3.u2.1 | it tells you how strongly a curve bends so how fast the direction changes per length and for a circle it's one over r so a big circle has almost none | 3: small circles have a lot and a straight line has zero
calc3.u2.2 | in a curve there's a force to the side and if you go twice as fast it's four times as big and the tires don't have enough grip
calc3.u2.3 | you integrate the velocity and add the starting position for the distance you integrate the speed
calc3.u2.3 | you integrate the velocity vector to get the position but you need to know where it started and for the distance you integrate the magnitude of the velocity
calc3.u2.acceleration | how the velocity changes and that can be the speed or the direction
calc3.u2.unit-tangent | the velocity divided by its length so it has length one and points where you're going
calc3.u3.0 | you only change one of the variables and treat the other one as a constant it's how steep it is if you walk in the x direction and there are two of them
calc3.u3.0 | you take the derivative for just one variable and act like the other one is a constant on a mountain that's how steep it is if you go exactly east | 3: two one for x and one for y
calc3.u3.1 | it's a vector with the partial derivatives and it points in the direction where it goes up the fastest the longer it is the steeper it is and it's perpendicular to the contour lines
calc3.u3.2 | the gradient points uphill so you walk in the opposite direction and check again after a while
calc3.u3.2 | the gradient shows you the steepest way up so you go in the opposite direction and after a few meters you have to calculate it again
calc3.u3.3 | you need the gradient of the temperature and the velocity of the fly and take the dot product and add it up
calc3.u3.function-of-two-variables | you put in two numbers like x and y and get out one number that's the height | 1: like a mountain landscape
calc3.u3.gradient | it's a vector with all the partial derivatives that shows the way up
calc3.u3.tangent-plane | a flat plane that touches the surface in one point so it's the best linear approximation
calc3.u4.0 | you set the partial derivatives equal to zero and solve the system then you use the second derivative test and if it's negative it's a saddle and if it's positive it's a max or a min
calc3.u4.1 | you're only allowed to be on the constraint and the best point is where the level curve is tangent to it there the gradients are parallel so gradient f is lambda times gradient g
calc3.u4.1 | the best point is where the constraint curve just touches a level curve so the gradients point in the same direction and then you solve gradient f equals lambda times gradient g together with the constraint
calc3.u4.2 | you write a formula for the surface area and the volume has to be four liters then you take the derivative and set it to zero
calc3.u4.3 | it measures how many mistakes it makes and the gradient says how to change the weights so it takes a tiny step and does that over and over
calc3.u4.3 | it guesses and there's a loss function that says how wrong it is and the gradient tells it how to change the weights to make the loss smaller and it repeats that many times
calc3.u4.constraint | something you have to stick to like only having a hundred dollars | 0: a rule you have to follow | 1: the amount of money you can spend
calc3.u4.saddle-point | it goes up in one direction and down in the other like on a horse | 1: neither
calc3.u5.0 | it adds up lots of little boxes under the surface you do the inner integral first and pretend that y is a constant and then you do the outer one
calc3.u5.0 | it adds up lots of tiny columns so you get the volume you start with the inner integral and treat y like a constant and then you do the outer integral
calc3.u5.1 | because a circle has ugly limits in x and y with polar you have the radius and the angle a little piece is like a curved rectangle and it gets wider when it's farther away from the center
calc3.u5.2 | you divide it into little cubes and multiply the density by the volume of each cube and then use a triple integral
calc3.u5.2 | cut it into tiny cubes multiply the density of each one by its volume and add it up with a triple integral
calc3.u5.3 | that's the center of mass it's the average of all the x and y values you integrate and divide by the area
calc3.u5.density | how much mass there is per volume
calc3.u5.region-of-integration | the area on the floor that you integrate over and it gives you the limits
calc3.u6.0 | it's the gradient of some potential function so only the start and end points matter and if you go in a loop you get zero you just subtract the potential at the two ends
calc3.u6.1 | they all connect the boundary of something with the inside like the fundamental theorem of calculus on the inside you have the curl or the divergence and on the boundary you have the flux
calc3.u6.1 | they all say that what happens on the inside is the same as what happens on the boundary like the fundamental theorem you integrate a derivative over the inside and get the field on the edge
calc3.u6.2 | you take the part of the current that goes in your direction and integrate it along the path and if it's against you it's negative
calc3.u6.3 | you measure how much water goes in and how much comes out if it's not the same there's a leak that's the divergence theorem
calc3.u6.3 | you measure how much water goes into the pipe and how much comes out and if there's a difference it has to leak that's the divergence theorem
calc3.u6.divergence | how much is flowing out of a point like if there's a source
calc3.u6.flux | how much stuff goes through a surface but only what goes straight through
calc3.u6.line-integral | you add up the field along a curve like for the work you do when you move something
linalg1.u1.0 | if the lines cross there's one solution if they're parallel there's no solution and if it's the same line twice there are infinitely many and nothing else is possible
linalg1.u1.0 | either one none or infinitely many if the lines cross it's one if they're parallel it's none and if they're on top of each other it's infinitely many | 3: no
linalg1.u1.1 | you put the coefficients in a matrix and then you add and subtract rows until it looks like a triangle with zeros and it's allowed because the answers don't change
linalg1.u1.2 | you have x y and z for the three kinds and you write three equations and then solve the system
linalg1.u1.2 | you call them c a and s and write down three equations one for the number of tickets one for the money and one for c equals two s and then solve them with elimination
linalg1.u1.3 | zero equals zero is always true so you have a free variable and infinitely many solutions but zero equals five can't be true so there's no solution
linalg1.u1.pivot | the first number in a row that isn't zero and you use it to get rid of the numbers under it
linalg1.u1.system-of-equations | a bunch of equations that all have to be true for the same x and y | 0: no there are a few
linalg1.u2.0 | you have to be able to get to any point by adding multiples of them but if they're parallel you just get a line because they're linearly dependent
linalg1.u2.1 | you check if b is a linear combination of them so you set up a system and find the coefficients if there's a solution then it's in the span and if it's inconsistent it's not
linalg1.u2.1 | you check whether you can write b as a combination of the two so you need numbers c and d and that's a system of equations and if it has a solution b is in the span
linalg1.u2.2 | the colors are like vectors and how much you take is the scalar everything you can mix is the span and another color only helps if it's not already a mix of the other ones
linalg1.u2.3 | because two four is just two times one two so they're parallel and it can only move on one line it would need a different direction
linalg1.u2.3 | because two four is double one two so it's the same direction and it can only fly back and forth on one line you'd need another direction
linalg1.u2.linearly-dependent | one of the vectors is a combination of the others so it doesn't add anything new
linalg1.u2.weight | the number in front of the vector it says how much of it you take
linalg1.u3.0 | you multiply the matrix by a vector and get a new vector the columns are where the basis vectors end up and all the others are combinations of them
linalg1.u3.0 | you multiply the matrix with a point and get out a new point and the first column tells you where one zero ends up and the second one where zero one ends up and everything else is a combination of those
linalg1.u3.1 | because it's one transformation after the other and a times b means you do b first if you rotate and then flip you get something different than if you flip first
linalg1.u3.2 | it uses a rotation matrix and multiplies every point with it and you can combine several matrices into one
linalg1.u3.2 | there's a rotation matrix and the computer multiplies each point by it and if you want to do more things you multiply the matrices together first
linalg1.u3.3 | with the inverse matrix but it only exists if the determinant isn't zero otherwise you've lost information
linalg1.u3.inverse-matrix | it reverses what the matrix did but it only exists if the determinant isn't zero
linalg1.u3.projection | you squash everything onto a line like a shadow and you can't undo that
linalg1.u4.0 | it tells you how much bigger areas get so if it's three they're three times bigger if it's zero everything is flat and a negative one means it's mirrored
linalg1.u4.1 | if the determinant is not zero the matrix has an inverse so you get a unique solution and if it's zero everything gets squished to a line and there's either no solution or infinitely many
linalg1.u4.1 | if the determinant isn't zero the matrix is invertible so there's exactly one solution if it's zero the matrix squashes everything flat and there's no solution or infinitely many | 1: there's exactly one
linalg1.u4.2 | you subtract the points to get two vectors take the determinant and divide by two
linalg1.u4.3 | the lines are nearly parallel and you have to divide by the determinant so small mistakes get really big
linalg1.u4.3 | when you solve it you divide by the determinant and dividing by something that tiny makes every little error huge and the lines are almost parallel
linalg1.u4.determinant | how much the area changes when you apply the matrix you calculate a times d minus b times c
linalg1.u4.row-swap | you exchange two rows and the determinant gets the opposite sign
linalg1.u4.singular | the determinant is zero so you can't invert it
linalg1.u5.0 | it's a set of vectors that span the whole space and are independent so you don't have too many and the number of vectors is the dimension you can choose different ones
linalg1.u5.0 | a basis is a set of independent vectors that can make every vector in the space and the dimension is how many you need there are many different bases but they all have the same number
linalg1.u5.1 | the column space is all the outputs you can get and the null space is everything that gets sent to zero the rank and the number of free variables add up to the number of columns
linalg1.u5.2 | only three of them are independent and the rest can be calculated from those so you can delete them
linalg1.u5.2 | only three columns have real information and the other seven are combinations of them so you can compress the table | 0: three
linalg1.u5.3 | the rank is two so the null space has dimension two as well and that means you can turn the motors in some way and the hand doesn't move
linalg1.u5.basis | the smallest set of vectors you need to get everywhere
linalg1.u5.change-of-basis | you describe the same vector with different basis vectors so the numbers change and you use a matrix for that
linalg1.u5.rank | the number of independent columns so the dimension of what comes out
linalg2.u1.0 | normally a matrix turns vectors into another direction but eigenvectors stay on their line they just get stretched and the eigenvalue tells you by how much
linalg2.u1.0 | a matrix usually changes the direction of a vector but there are special vectors that stay on the same line and only get longer or shorter and the eigenvalue is how much
linalg2.u1.1 | you subtract lambda from the diagonal and set the determinant to zero and solve it then you plug each lambda back in and solve the system you can check with the trace
linalg2.u1.2 | the axis from the north pole to the south pole because it doesn't move so the eigenvalue is one
linalg2.u1.2 | the axis it spins around because it doesn't move at all so the eigenvalue is one
linalg2.u1.3 | the bridge vibrates at those frequencies and if people walk at the same frequency it gets stronger until it breaks so they design it differently
linalg2.u1.eigenvector | a vector that doesn't change its direction it only gets longer or shorter
linalg2.u1.eigenvector | a vector that only gets stretched by the matrix but keeps its direction
linalg2.u1.trace | the sum of the diagonal and it's also the sum of the eigenvalues
linalg2.u2.0 | because the matrix just stretches in those directions so it's a diagonal matrix and for the hundredth power you take the eigenvalues to the power of a hundred and then change back to the original basis
linalg2.u2.1 | it's when the percentages don't change anymore because the same amount goes in and out it's the eigenvector for eigenvalue one and then you scale it so it sums to one
linalg2.u2.1 | it's the distribution that doesn't change anymore when you apply the matrix so it's the eigenvector with eigenvalue one and you scale it so that it adds up to one | 1: the same amount goes in and out
linalg2.u2.2 | you need the probabilities that a bike goes from one station to another then you multiply again and again until it becomes stable
linalg2.u2.3 | you make a matrix that gives you next year's numbers and check if the biggest eigenvalue is greater than one and the eigenvector tells you the ratio
linalg2.u2.3 | you put it in a matrix that takes you from this year to the next one and if the largest eigenvalue is bigger than one they keep growing | 2: it shows the ratio of young ones to adults
linalg2.u2.matrix-power | multiplying the matrix by itself a bunch of times and with the eigenvalues it's easy because you only raise those to the power | 0: doing it over and over
linalg2.u2.steady-state | when the percentages stay the same from one step to the next | 1: one
linalg2.u3.0 | it's like the shadow of the vector on the line and the rest is perpendicular any other point would be further away because of the hypotenuse you calculate it with the dot product
linalg2.u3.0 | it's the shadow of the vector on the line and the rest is perpendicular to the line so every other point is farther away because of pythagoras | 3: with the dot product
linalg2.u3.1 | they're all length one and perpendicular so you get the coordinates with dot products you use gram schmidt so you subtract the projections and then normalize
linalg2.u3.2 | the sound is a long list of numbers and you take the dot product with the music directions the noise goes away because it's orthogonal
linalg2.u3.2 | you think of the sound as a big vector and project it onto the directions of the music and the noise is mostly perpendicular so it's gone
linalg2.u3.3 | you walk at a ninety degree angle to the road and arrive at the closest point and the path you walked is the difference
linalg2.u3.error-vector | the difference between the vector and its projection and it's perpendicular to the line
linalg2.u3.orthogonal-matrix | a matrix that only rotates or reflects so the lengths stay the same and the inverse is just the transpose
linalg2.u4.0 | you look at how far every point is from the line square it and take the line with the smallest total you can calculate it with the normal equations
linalg2.u4.1 | a x is always in the column space but b isn't in there so you take the projection and the error is perpendicular
linalg2.u4.1 | you take the x where a x is as close as possible to b so that's the projection of b onto the column space and the error is at a right angle to it | 1: outside of the column space | 3: it's perpendicular
linalg2.u4.2 | you take data from houses that were already sold and find the best coefficients for size and age so that the errors are as small as possible
linalg2.u4.3 | it has too many parameters so it memorized the noise you should test it on new data
linalg2.u4.3 | it's overfitting it had too many parameters and just memorized the points with all the noise you should test it on data it hasn't seen
linalg2.u4.best-fit-line | the line where the sum of the squared errors is the smallest | 1: the average point
linalg2.u4.model | a formula that tries to describe the data and you have to find the right parameters
linalg2.u4.overfitting | when the model has memorized the training data but it's bad with new data
linalg2.u5.0 | if you mirror it on the diagonal it's the same the eigenvalues are always real and the eigenvectors are at right angles so it stretches a circle into an ellipse
linalg2.u5.0 | they're the same if you flip them over the diagonal and all the eigenvalues are real and the eigenvectors are orthogonal | 3: it becomes an ellipse
linalg2.u5.1 | you can write any matrix as a rotation then a stretch and another rotation the singular values are how much it stretches and the rank is how many aren't zero
linalg2.u5.2 | the picture is a matrix of pixels it splits it into layers and you only keep the most important ones
linalg2.u5.2 | a photo is a big matrix of brightness values and the svd splits it into layers and you only keep the most important ones and throw away the rest
linalg2.u5.3 | every student is a point and you look for the direction with the most variance and you usually only need a few of them
linalg2.u5.low-rank-approximation | you only keep the biggest singular values so you need less memory and it still looks almost the same
linalg2.u5.singular-value | how much the matrix stretches in one of the main directions and it can't be negative
ode.u1.0 | it's an equation with derivatives so it tells you how fast something changes the solution isn't a number it's a function and there are infinitely many because of the constant you can check it by plugging it in
ode.u1.0 | it tells you how fast something is changing and the solution is a function there are lots of them and you can plug it in to check
ode.u1.1 | it's when the derivative is zero so nothing changes and it stays like that it's stable if you go back to it after a little push and unstable if you move away from it
ode.u1.2 | the equations tell you how the weather is changing and the computer calculates a tiny bit into the future and does that over and over again
ode.u1.2 | they know how the pressure and temperature are changing right now so they calculate what it'll be a minute later and then use that to calculate the next minute and so on
ode.u1.3 | when there's more water it flows out faster and at some point the same amount flows out as comes in so it's in equilibrium
ode.u1.Euler's-method | you go a small step in the direction of the slope and then calculate the slope again
ode.u1.equilibrium | when the slope is zero and it doesn't change anymore
ode.u1.initial-condition | what the value is at the beginning so you know which solution it is | 1: to figure out the constant
ode.u2.0 | when the growth is proportional to the amount for example it doubles every hour and it always takes the same time to double but it can't go on forever because there's not enough food
ode.u2.1 | you say s of t is the amount of salt and the derivative is the rate in minus the rate out and the rate is the concentration times the flow and you need the initial amount
ode.u2.1 | you say y is how much salt there is and then y prime is the salt that comes in minus the salt that goes out and going out is the concentration times how much water flows out and you also need the initial amount
ode.u2.2 | tea cools down to room temperature so you measure it now and again ten minutes later and then you calculate back to when it was a hundred degrees
ode.u2.3 | first they grow exponentially then there isn't enough food anymore and in the end they reach the carrying capacity
ode.u2.3 | they multiply really fast at first but then there isn't enough grass and the population levels off at the carrying capacity
ode.u2.exponential-growth | the more there is the more gets added so it doubles again and again
ode.u2.half-life | how long it takes until half of it is gone and that's always the same
ode.u2.terminal-velocity | when the air resistance is as strong as gravity so you don't speed up anymore | 1: it stays the same
ode.u3.0 | because if you take the derivative of an exponential you get the same thing back so you can cancel it and you get a quadratic equation for r and with the two solutions you make a linear combination
ode.u3.0 | because when you differentiate e to the r t you get r times the same thing so you can divide it out and you get a quadratic equation for r and the two solutions give you two functions and you can combine them with constants
ode.u3.1 | if they're negative it decays if they're positive it blows up it grows and if they're complex it oscillates and the real part tells you if it gets bigger or smaller
ode.u3.2 | it's second order so you get two constants you need the starting position and the starting velocity
ode.u3.2 | because it's a second order equation so there are two constants you need to know the position at the start and the speed at the start
ode.u3.3 | the weight is a constant force on the right hand side so you guess a constant and then add the homogeneous solution
ode.u3.general-solution | the solution with the constants c one and c two in it so it covers every possible solution
ode.u3.homogeneous | there's a zero on the right side so there's no outside force
ode.u4.0 | if the spring is stiffer it goes faster and if the mass is heavier it goes slower omega is the square root of k over m and it doesn't depend on the amplitude
ode.u4.1 | with little damping it keeps swinging with too much it takes forever and critical damping is right in between so that's best for a door
ode.u4.1 | if there's too little damping it keeps swinging back and forth if there's too much it takes forever to close and critical damping is exactly in between that's what i'd want for a door
ode.u4.2 | you have to push at the right time so every push gives it more energy and that's resonance
ode.u4.3 | the car is on springs and the shock absorbers absorb the energy otherwise it would bounce up and down all the time
ode.u4.3 | they turn the bouncing energy into heat with oil the springs alone would make the car bounce up and down for a long time after each bump
ode.u4.period | how long one full swing takes and it's longer if the mass is heavier
ode.u4.resonance | if you push something at its natural frequency it gets bigger and bigger
ode.u4.steady-state | what's left after a long time and it moves with the same frequency as the force from outside
ode.u5.0 | first you transform both sides then you solve for y then you do partial fractions and then look it up in the table to go back
ode.u5.0 | you take the laplace transform of both sides plug in the initial values and then solve for big y with algebra then you use partial fractions and look in the table to get back to the time function
ode.u5.1 | because derivatives become multiplication with s and the initial values are already included and it's linear so you can do each part by itself and then there are no derivatives anymore
ode.u5.2 | you use a step function for turning it on and subtract another one that starts two hours later the delay is just an exponential factor
ode.u5.2 | with step functions one turns it on and then you subtract another one later to turn it off and the laplace transform of that is easy because a delay is just e to the minus c s
ode.u5.3 | the hit is an impulse and then the bridge vibrates at its natural frequency so you know how it will respond to wind
ode.u5.Laplace-transform | it changes a function of t into a function of s so that derivatives turn into multiplication
ode.u5.pole | where the bottom of the fraction is zero and it tells you if the solution grows or dies out
ode.u5.step-function | it's zero and then it jumps to one like when you turn something on
ode.u6.0 | if you start on an eigenvector you stay on that line and it grows exponentially with the eigenvalue as the rate and the general solution is a combination of those and the initial condition gives you the constants
ode.u6.1 | if they're negative everything goes into the point if one is positive it goes away and if they're complex you get a spiral and the real part tells you whether it goes in or out
ode.u6.1 | if both are negative everything goes to the equilibrium if one is positive it moves away and if they're complex it spirals and the real part tells you if the spiral goes in or out | 0: they all go to the middle
ode.u6.2 | when there are lots of rabbits the foxes have a lot to eat so there are more foxes then the rabbits get eaten so there are fewer rabbits and then the foxes starve and it starts over
ode.u6.3 | it has a sensor for the angle and the motors correct it and it's stable if the eigenvalues are negative
ode.u6.3 | sensors measure how much it's tilted and the motors push it back and if the eigenvalues are negative the tilt goes back to zero
ode.u6.phase-plane | you plot x and y against each other and not against time so you see the paths
ode.u6.saddle | some paths come in and others go out so it's unstable
em.u1.0 | it depends on how big the charges are and the distance squared so if you go twice as far it's four times weaker and if they have the same sign they repel
em.u1.1 | a charge creates a field around it and it's force per charge it goes away from positive charges and toward negative ones and if you know it you can find the force on any other charge
em.u1.1 | a charge creates a field around itself and the field tells you the force per coulomb and it points away from plus so you can calculate the force on any charge you put there
em.u1.2 | there's an electric field that pushes the drops up or down and you can change the voltage to make it stronger so they land somewhere else
em.u1.3 | electrons get transferred to the balloon so it's negatively charged and it attracts the positive charges in the wall
em.u1.3 | when you rub it electrons go from your hair to the balloon so it gets negative and then it attracts the positive part of the wall
em.u1.conductor | a material where electrons can move around freely like copper
em.u1.insulator | something that doesn't let current through like rubber or plastic
em.u2.0 | the flux through a closed surface is the charge inside divided by epsilon charges outside don't matter and it's useful when you have symmetry
em.u2.0 | the flux through a closed surface only depends on the charge inside so if something's symmetrical like a sphere you can get the field really easily and charges outside don't matter
em.u2.1 | it's the energy per charge and it's the difference between two points the field goes from high to low voltage and it's the negative gradient
em.u2.2 | because a car is made of metal and the charge stays on the outside so there's no electric field inside
em.u2.2 | the car is a metal cage so the electricity stays on the outside and there's no field inside of it
em.u2.3 | the battery charges a capacitor and the energy gets stored there and then it's released all at once
em.u2.capacitor | two metal plates that can store charge
em.u2.capacitor | two metal plates that store charge
em.u2.grounded | it's connected to the ground so the charge can go away | 0: the ground
em.u3.0 | the current going into a junction equals the current going out because charge can't just disappear and the voltages in a loop add up to zero so the battery voltage gets used up by the resistors
em.u3.1 | in series the current is the same and you add the resistances and in parallel the voltage is the same and the total resistance gets smaller
em.u3.1 | in series everything is in one line so it's the same current and the resistances add up and in parallel they all have the same voltage and the resistance goes down because there are more paths | 3: it's lower than each one alone
em.u3.2 | because the power loss is current squared times resistance so with high voltage you need less current and lose less energy
em.u3.3 | so every lamp gets the full voltage and if one breaks the other ones still work and the fuse melts if there's too much current so there's no fire
em.u3.3 | then all of them get the same voltage and if one lamp is broken the others still work and the fuse stops the current if it's too high so nothing burns
em.u3.current | how much charge goes through a wire per second
em.u3.parallel-circuit | the current can go different ways and all of them have the same voltage
em.u3.resistance | how much something stops the current like a really long wire
em.u4.0 | it only works on moving charges and the force is perpendicular to the velocity so it only changes the direction and it always pulls toward the center so you get a circle
em.u4.0 | it only pushes on charges that are moving and always sideways so it doesn't get faster it just changes direction all the time and that gives you a circle
em.u4.1 | there's a coil between magnets and when there's current the wires get pushed one side goes up and the other side goes down so it spins and the commutator switches the current
em.u4.2 | the sun sends out charged particles and earth's magnetic field guides them to the poles and then they hit the atmosphere
em.u4.2 | there are particles from the sun and the magnetic field of the earth steers them to the poles where they crash into the air and make it glow
em.u4.3 | when you run a current through the coil it becomes a magnet with an iron core it's really strong and you can turn it off to drop the car
em.u4.magnetic-force | it pushes a moving charge sideways so it doesn't change the speed just the direction
em.u4.solenoid | a wire wound into a long coil and the field inside is really uniform
em.u5.0 | you move the magnet in and out of the coil so the flux changes and if you move it faster you get more voltage and also if you have more loops
em.u5.1 | the current makes its own magnetic field and it opposes the change otherwise it would keep getting stronger and you'd have free energy
em.u5.1 | the current that gets induced makes a magnetic field that fights the change and it has to be like that because otherwise you'd get energy for free | 2: it would get stronger and stronger forever
em.u5.2 | there's a coil in the pad with a changing magnetic field and it induces a current in the coil in the phone
em.u5.3 | the magnetic field changes in the metal and that creates eddy currents and they slow the train down
em.u5.3 | the magnets move past the rail and that induces currents in the metal and those make a magnetic field that slows the train down
em.u5.Faraday's-law | the faster the magnetic flux changes the more voltage you get and more loops help too
em.u5.alternating-current | current that keeps going back and forth like sixty times a second
em.u5.transformer | it has two coils and changes the voltage
em.u6.0 | it's an electromagnetic wave when the electric field changes it makes a magnetic field and that makes an electric field again so it doesn't need any air
em.u6.0 | light is an electromagnetic wave the electric field makes the magnetic field and the magnetic field makes the electric field so it keeps itself going and doesn't need any material | 1: it creates a magnetic one
em.u6.1 | electric fields come from charges there are no magnetic monopoles a changing magnetic field creates an electric field and a current creates a magnetic field
em.u6.2 | it sends a radio signal and it bounces off the plane and comes back and you multiply the time by the speed of light and divide by two
em.u6.2 | it sends a pulse and it gets reflected by the plane and you measure how long it takes and multiply by the speed of light and divide by two because it goes there and back
em.u6.3 | because light is slower in glass and if it hits the side at a shallow angle it gets completely reflected and it does that over and over
em.u6.Maxwell's-equations | four equations that describe electricity and magnetism
em.u6.wavelength | how far it is from one peak to the next and it's shorter when the frequency is higher
em.u6.wavelength | how long one wave is from one peak to the next one and if it's short the frequency is high
";

        [Test]
        public void EverydayAnswersComeAcross()
        {
            var problems = new List<string>();
            var courses = new HashSet<string>();
            foreach (var line in Said.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var cut = line.Split('|').Select(p => p.Trim()).ToArray();
                var name = cut[0].Split(new[] { '.' }, 3);
                var topic = StoryBook.Courses.First(c => c.Id == name[0]).Topics[int.Parse(name[1].Substring(1)) - 1];
                courses.Add(topic.Key);
                var prompt = int.TryParse(name[2], out int n) ? topic.Talk.Prompts[n] : About(topic, name[2]);
                var replies = cut.Skip(2).Select(r => r.Split(new[] { ':' }, 2)).ToDictionary(r => int.Parse(r[0]), r => r[1]);
                var exam = new OralExam(new[] { prompt });
                exam.Reply(cut[1]);
                while (!exam.Finished)
                {
                    int idea = prompt.Ideas.ToList().IndexOf(exam.Asked);
                    exam.Reply(replies.TryGetValue(idea, out var reply) ? reply : "");
                    if (exam.Answers[0].Marks[idea] == OralMark.Missing) problems.Add($"{cut[0]}: \"{prompt.Ideas[idea].Idea}\" isn't heard in \"{cut[1]}\", then \"{reply}\"");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.AreEqual(54, courses.Count, "topics with answers");
        }

        private static OralPrompt About(StoryTopic topic, string word)
        {
            var term = topic.Talk.Terms.First(t => t.Word.Replace(' ', '-') == word);
            return new OralPrompt(OralKind.Term, term.AsQuestion, term.Ideas.ToArray());
        }
    }
}
