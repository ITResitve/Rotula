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
// Search on the Knowledge Base hub and compatibility with old manual anchors.
(function(){
  const input=document.getElementById('search');
  const cards=[...document.querySelectorAll('.kb-card')];
  if(input && cards.length){
    const cats=[...document.querySelectorAll('.kb-category')];
    const none=document.getElementById('kb-no-results');
    function filterKb(){
      const q=input.value.trim().toLowerCase();
      let shown=0;
      cards.forEach(card=>{
        const hit=!q || card.textContent.toLowerCase().includes(q);
        card.hidden=!hit;
        if(hit) shown++;
      });
      cats.forEach(cat=>{cat.hidden=![...cat.querySelectorAll('.kb-card')].some(c=>!c.hidden);});
      if(none) none.hidden=shown!==0;
    }
    input.addEventListener('input',filterKb);
  }
  if(document.body.dataset.page==='kb-hub' && location.hash && /^#[A-Za-z0-9_-]+$/.test(location.hash) && !document.querySelector(location.hash)){
    location.replace('manual.html'+location.hash);
  }
})();
