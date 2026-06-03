// DASHBOARD
// Display current time in HH:MM AM/PM format and update every minute
function updateTime() {
    const timeElement = document.getElementById('currentTime');
    const now = new Date();
    let hours = now.getHours();
    const minutes = now.getMinutes();
    const ampm = hours >= 12 ? 'PM' : 'AM';

    hours = hours % 12;
    hours = hours ? hours : 12; // the hour '0' should be '12'
    const minutesStr = minutes < 10 ? '0' + minutes : minutes;
    timeElement.textContent = `${hours}:${minutesStr} ${ampm}`;
}

// Initial call
updateTime();

// Update every minute
setInterval(updateTime, 60000);

// LEAVE

const monthInput = document.getElementById("monthPicker");

const today = new Date();
const month = today.toISOString().slice(0,7);
monthInput.value = month;

// CELEBRATION//

const checkboxes = document.querySelectorAll(".cb-check");
const popup = document.getElementById("popup");
const sendBtn = document.getElementById("sendBtn");

let anyChecked = false;

checkboxes.forEach(cb=>{
  cb.addEventListener("change",()=>{
    anyChecked = [...checkboxes].some(c=>c.checked);
  });
});

sendBtn.onclick = ()=>{
  if(!anyChecked){
    alert("Please select at least one person");
    return;
  }
  popup.style.display = "block";
};

function closePopup(){
  popup.style.display = "none";
}

function sendWish(){
  const msg = document.getElementById("msgText").value;
  if(msg.trim()===""){
    alert("Message cannot be empty");
    return;
  }
  alert("Wish sent successfully!");
  popup.style.display="none";
  document.getElementById("msgText").value="";
  checkboxes.forEach(c=>c.checked=false);
}

// ANNOUNCEMENT//

function openForm(){
  document.getElementById("annModal").style.display="block";
}

function closeForm(){
  document.getElementById("annModal").style.display="none";
}

function publishAnn(){
  let title = document.getElementById("title").value;
  let desc = document.getElementById("desc").value;
  let from = new Date(document.getElementById("fromDate").value);
  let to = new Date(document.getElementById("toDate").value);

  if(!title || !desc || !from || !to){
    alert("Fill all fields");
    return;
  }

  document.getElementById("annTitle").innerText = title;
  document.getElementById("annDesc").innerText = desc;
  document.getElementById("annDate").innerText = from.toDateString();
  document.getElementById("annBox").style.display="flex";

  setInterval(()=>{
    if(new Date() > to){
      document.getElementById("annBox").style.display="none";
    }
  },60000);

  closeForm();
}

 
// ATTENDANCE//

let attxSeconds = 0;
let attxInterval = null;

function updateAttxDateTime(){
  const now = new Date();
  document.getElementById("attxDateTime").innerText =
    now.toLocaleString('en-IN',{
      weekday:'short',
      day:'2-digit',
      month:'short',
      year:'numeric',
      hour:'2-digit',
      minute:'2-digit'
    });
}
setInterval(updateAttxDateTime,1000);
updateAttxDateTime();

function attxStart(){
  if(attxInterval) return;

  const now = new Date();
  document.getElementById("punchInTime").innerText =
    "Punch In: " + now.toLocaleTimeString('en-IN',{hour:'2-digit',minute:'2-digit'});
  document.getElementById("punchOutTime").innerText = "Punch Out: --:--";

  document.getElementById("attxMsg").innerText = "Punch In successful";

  attxInterval = setInterval(() => {
    attxSeconds++;
    document.getElementById("attxTimer").innerText = formatTime(attxSeconds);
  }, 1000);
}

function attxStop(){
  if(!attxInterval) return;

  clearInterval(attxInterval);
  attxInterval = null;

  const now = new Date();
  document.getElementById("punchOutTime").innerText =
    "Punch Out: " + now.toLocaleTimeString('en-IN',{hour:'2-digit',minute:'2-digit'});

  document.getElementById("attxMsg").innerText = "Punch Out successful";
}

function formatTime(sec){
  const h = String(Math.floor(sec / 3600)).padStart(2,'0');
  const m = String(Math.floor((sec % 3600) / 60)).padStart(2,'0');
  const s = String(sec % 60).padStart(2,'0');
  return `${h}:${m}:${s}`;
}



// HOLIDAY AND LATE COMING//

function openHolidayCal(){
  document.getElementById("hlfHolidayInput").showPicker();
}

function openLateCal(){
  document.getElementById("hlfLateInput").showPicker();
}

document.getElementById("hlfHolidayInput").addEventListener("change", function(){
  const d = new Date(this.value);
  const options = {
    day:'2-digit',
    month:'short',
    year:'numeric',
    weekday:'short'
  };
  document.getElementById("hlfHolidayText").innerText =
    d.toLocaleDateString('en-IN', options);
});