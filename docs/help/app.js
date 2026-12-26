// Client-side filtering of the topic list and sections; the page works without it too.
(function(){
  const input=document.getElementById('search');
  if(!input) return;
  const links=[...document.querySelectorAll('#toc a')];
  const sections=[...document.querySelectorAll('section')];
  function filter(){
    const q=input.value.trim().toLowerCase();
    links.forEach(a=>{const id=a.getAttribute('href').slice(1);const sec=document.getElementById(id);const hit=!q||a.textContent.toLowerCase().includes(q)||sec.textContent.toLowerCase().includes(q);a.classList.toggle('hidden',!hit);if(sec)sec.classList.toggle('hidden',!hit);});
  }
  input.addEventListener('input',filter);
  // Highlight the topic that is currently in view in the sidebar.
  const nav=new Set(links);
  if('IntersectionObserver' in window){
    const obs=new IntersectionObserver(es=>{es.forEach(e=>{if(e.isIntersecting){links.forEach(a=>a.classList.remove('active'));const a=links.find(a=>a.getAttribute('href')==='#'+e.target.id);if(a)a.classList.add('active');}})},{rootMargin:'-10% 0px -80% 0px'});
    sections.forEach(s=>obs.observe(s));
  }
})();
