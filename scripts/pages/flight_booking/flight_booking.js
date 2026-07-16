/* =========================
   BACK BUTTON
========================= */

const backButton = document.getElementById("backButton");


if(backButton){

    backButton.addEventListener("click",(e)=>{

        e.preventDefault();

        history.back();

    });

}



/* =========================
   BOOKING DATA
========================= */


const bookingData = {


    from:"Baku",

    to:"Paris",

    departureDate:"24 Jul 2026",

    returnDate:"30 Jul 2026",

    passengers:2,

    cabinClass:"Economy"


};



document.getElementById("summaryFrom").textContent =
bookingData.from;


document.getElementById("summaryTo").textContent =
bookingData.to;


document.getElementById("summaryDeparture").textContent =
bookingData.departureDate;


document.getElementById("summaryReturn").textContent =
bookingData.returnDate;


document.getElementById("summaryPassengers").textContent =
bookingData.passengers;


document.getElementById("summaryClass").textContent =
bookingData.cabinClass;





/* =========================
   FLIGHTS DATA
========================= */


const allFlights = [


{

id:1,

airline:"Eiphorus Airlines",

flightNumber:"EA201",


route:{
    from:"Baku",
    to:"Paris"
},


schedule:{

departureDate:"24 Jul 2026",

returnDate:"30 Jul 2026",

departure:"08:15",

arrival:"12:45",

duration:"5h 30m"

},


aircraft:"Airbus A320",

passengers:2,

cabinClass:"Economy",

stops:0,

price:289


},



{

id:2,

airline:"Eiphorus Airlines",

flightNumber:"EA315",


route:{
    from:"Baku",
    to:"Paris"
},


schedule:{

departureDate:"24 Jul 2026",

returnDate:"30 Jul 2026",

departure:"13:20",

arrival:"17:55",

duration:"5h 35m"

},


aircraft:"Airbus A320",

passengers:2,

cabinClass:"Economy",

stops:0,

price:329


},



{

id:3,

airline:"Eiphorus Airlines",

flightNumber:"EA427",


route:{
    from:"Baku",
    to:"Paris"
},


schedule:{

departureDate:"24 Jul 2026",

returnDate:"30 Jul 2026",

departure:"19:10",

arrival:"23:35",

duration:"5h 25m"

},


aircraft:"Airbus A320",

passengers:2,

cabinClass:"Economy",

stops:0,

price:365


}


];




let displayedFlights = [...allFlights];





/* =========================
   ELEMENTS
========================= */


const flightResults =
document.getElementById("flightResults");


const flightCount =
document.getElementById("flightCount");





/* =========================
   RENDER
========================= */


function renderFlights(){


flightResults.innerHTML="";



displayedFlights.forEach(flight=>{


flightResults.innerHTML += `


<div class="flight-card">


<div class="flight-info">



<div class="flight-route">

${flight.route.from} → ${flight.route.to}

</div>




<div class="flight-details">


<span>
<strong>Airline:</strong>
${flight.airline}
</span>



<span>
<strong>Flight:</strong>
${flight.flightNumber}
</span>



<span>
<strong>Date:</strong>
${flight.schedule.departureDate}
</span>



<span>
<strong>Departure:</strong>
${flight.schedule.departure}
</span>



<span>
<strong>Arrival:</strong>
${flight.schedule.arrival}
</span>



<span>
<strong>Duration:</strong>
${flight.schedule.duration}
</span>



<span>
<strong>Aircraft:</strong>
${flight.aircraft}
</span>



<span>
<strong>Cabin class:</strong>
${flight.cabinClass}
</span>



<span>
<strong>Passengers:</strong>
${flight.passengers}
</span>


</div>


</div>





<div class="flight-price">


<h3>

$${flight.price}

</h3>


<p>

per passenger

</p>



<button
class="select-flight"
data-id="${flight.id}">


Select flight


</button>


</div>


</div>


`;


});



flightCount.textContent =
displayedFlights.length;



}





renderFlights();







/* =========================
   SELECT FLIGHT
========================= */


document.addEventListener("click",(e)=>{


if(!e.target.classList.contains("select-flight"))

return;



const id =
Number(e.target.dataset.id);



const selectedFlight =
allFlights.find(
flight=>flight.id===id
);




const finalBooking = {


...bookingData,


flight:selectedFlight


};



localStorage.setItem(

"selectedBooking",

JSON.stringify(finalBooking)

);



window.location.href =

"../services/seat_selection.html";



});








/* =========================
   SORT
========================= */


const sortSelect =
document.getElementById("sortFlights");



if(sortSelect){


sortSelect.addEventListener("change",()=>{


const value =
sortSelect.value;



if(value==="price-low"){


displayedFlights.sort(
(a,b)=>a.price-b.price
);


}



if(value==="price-high"){


displayedFlights.sort(
(a,b)=>b.price-a.price
);


}




if(value==="departure"){


displayedFlights.sort(

(a,b)=>

a.schedule.departure.localeCompare(
b.schedule.departure
)

);


}





if(value==="duration"){


displayedFlights.sort(

(a,b)=>

parseInt(a.schedule.duration) -
parseInt(b.schedule.duration)

);


}





renderFlights();



});


}








/* =========================
   FILTERS
========================= */


const filterAirline =
document.getElementById("filterAirline");


const filterCabin =
document.getElementById("filterCabin");


const filterStops =
document.getElementById("filterStops");





function applyFilters(){



displayedFlights =
allFlights.filter(flight=>{


let valid=true;



if(
filterAirline.value !== "all"
&&
filterAirline.value==="eiphorus"
){

valid =
flight.airline==="Eiphorus Airlines";

}



if(
filterCabin.value !== "all"
){

valid =
valid &&
flight.cabinClass===filterCabin.value;

}



if(
filterStops.value==="direct"
){

valid =
valid &&
flight.stops===0;

}



return valid;



});



renderFlights();



}




[
filterAirline,
filterCabin,
filterStops

].forEach(select=>{


if(select){

select.addEventListener(
"change",
applyFilters
);


}


});







/* =========================
   MODIFY SEARCH
========================= */


const modifyButton =
document.getElementById("modifySearch");



if(modifyButton){


modifyButton.addEventListener(
"click",
()=>{


history.back();


});


}