const toggle = document.getElementById("togglePassword");
const password = document.getElementById("password");

toggle.addEventListener("click", () => {
  password.type = password.type === "password" ? "text" : "password";
  toggle.classList.toggle("fa-eye-slash");
});

function openReset(){
  document.getElementById("loginForm").classList.add("hidden");
  document.getElementById("resetForm").classList.remove("hidden");
}

function backToLogin(){
  document.getElementById("resetForm").classList.add("hidden");
  document.getElementById("loginForm").classList.remove("hidden");
}

function togglePass(id,icon){
  const field = document.getElementById(id);
  field.type = field.type === "password" ? "text" : "password";
  icon.classList.toggle("fa-eye-slash");
}